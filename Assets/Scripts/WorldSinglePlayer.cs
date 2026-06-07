using System;
using System.Collections;
using System.Collections.Generic;
using Minecraft.Configurations;
using UnityEngine;
using static Minecraft.Rendering.LightingUtility;
using static Minecraft.WorldConsts;

namespace Minecraft
{
    internal class WorldSinglePlayer : World
    {
        [NonSerialized] private Stack<Vector3Int> m_BlocksToLightQueue; // 这个也不用锁了，只会在主线程被使用
        [NonSerialized] private Stack<Vector3Int> m_ImportantBlocksToLightQueue;
        [NonSerialized] private Queue<Vector3Int> m_BlocksToTickQueue; // 这个不用锁，只会在主线程被使用

        // 延迟 tick：没到流动时间的方块按"目标帧"分组挂起，挂起期间不占用每帧 tick 配额
        [NonSerialized] private Dictionary<int, HashSet<Vector3Int>> m_DelayedTickQueue;
        [NonSerialized] private List<int> m_DueDelayedFramesCache;

        protected override IEnumerator OnInitialize()
        {
            yield return null;

            m_BlocksToLightQueue = new Stack<Vector3Int>();
            m_ImportantBlocksToLightQueue = new Stack<Vector3Int>();
            m_BlocksToTickQueue = new Queue<Vector3Int>();
            m_DelayedTickQueue = new Dictionary<int, HashSet<Vector3Int>>();
            m_DueDelayedFramesCache = new List<int>();
            StartCoroutine(EnablePlayer());
        }

        protected override void OnUpdate()
        {
            LightBlocks();
            TickBlocks();
        }

        private void LightBlocks()
        {
            // TODO: 优化

            int limit = MaxLightBlockCountPerFrame; // 防止卡死
            LightBlocks(m_ImportantBlocksToLightQueue, ref limit, ModificationSource.PlayerAction);
            LightBlocks(m_BlocksToLightQueue, ref limit, ModificationSource.InternalOrSystem);
        }

        private void LightBlocks(Stack<Vector3Int> queue, ref int limit, ModificationSource source)
        {
            while (limit-- > 0 && queue.Count > 0)
            {
                Vector3Int blockPos = queue.Pop();

                if (blockPos.y < 0 || blockPos.y >= ChunkHeight)
                {
                    continue;
                }

                if (!ChunkManager.GetChunk(ChunkPos.GetFromAny(blockPos.x, blockPos.z), false, out _))
                {
                    // 我不想管这个了，如果有人有好的算法请告诉我！
                    // m_BlocksToLightQueue.Push(blockPos);
                    // break;
                    continue;
                }

                int x = blockPos.x;
                int y = blockPos.y;
                int z = blockPos.z;

                BlockData block = RWAccessor.GetBlock(x, y, z);
                int opacity = Mathf.Max(block.LightOpacity, 1);
                int finalLight = 0;

                if (opacity < MaxLight || block.LightValue > 0) // 不然就是0
                {
                    int max = RWAccessor.GetAmbientLight(x + 1, y, z);
                    int temp;

                    if ((temp = RWAccessor.GetAmbientLight(x - 1, y, z)) > max)
                        max = temp;

                    if ((temp = RWAccessor.GetAmbientLight(x, y + 1, z)) > max)
                        max = temp;

                    if ((temp = RWAccessor.GetAmbientLight(x, y - 1, z)) > max)
                        max = temp;

                    if ((temp = RWAccessor.GetAmbientLight(x, y, z + 1)) > max)
                        max = temp;

                    if ((temp = RWAccessor.GetAmbientLight(x, y, z - 1)) > max)
                        max = temp;

                    finalLight = max - opacity;

                    if (block.LightValue > finalLight)
                    {
                        finalLight = block.LightValue; // 假设这个值一定是合法的（不过确实应该是合法的）
                    }
                    else if (finalLight < 0)
                    {
                        finalLight = 0;
                    }
                    //else if (finalLight > MaxLight)
                    //{
                    //    finalLight = MaxLight;
                    //}
                }

                if (RWAccessor.SetAmbientLightLevel(x, y, z, finalLight, source))
                {
                    queue.Push(new Vector3Int(x - 1, y, z));
                    queue.Push(new Vector3Int(x, y - 1, z));
                    queue.Push(new Vector3Int(x, y, z - 1));
                    queue.Push(new Vector3Int(x + 1, y, z));
                    queue.Push(new Vector3Int(x, y + 1, z));
                    queue.Push(new Vector3Int(x, y, z + 1));
                }
            }
        }

        private void TickBlocks()
        {
            PromoteDelayedTicks();

            int count = m_BlocksToTickQueue.Count;

            if (count > MaxTickBlockCountPerFrame)
            {
                count = MaxTickBlockCountPerFrame; // 防止卡死
            }

            while (count-- > 0)
            {
                Vector3Int blockPos = m_BlocksToTickQueue.Dequeue();
                int x = blockPos.x;
                int y = blockPos.y;
                int z = blockPos.z;
                RWAccessor.GetBlock(x, y, z)?.Tick(this, x, y, z);
            }
        }

        IEnumerator EnablePlayer()
        {
            yield return new WaitForSeconds(5);
            GameObject.FindGameObjectWithTag("Player").GetComponent<Minecraft.Entities.PlayerEntity>().enabled = true;
        }

        public override void LightBlock(int x, int y, int z, ModificationSource source)
        {
            if (source == ModificationSource.InternalOrSystem)
            {
                m_BlocksToLightQueue.Push(new Vector3Int(x, y, z));
            }
            else
            {
                m_ImportantBlocksToLightQueue.Push(new Vector3Int(x, y, z));
            }
        }

        public override void TickBlock(int x, int y, int z)
        {
            m_BlocksToTickQueue.Enqueue(new Vector3Int(x, y, z));
            m_BlocksToTickQueue.Enqueue(new Vector3Int(x - 1, y, z));
            m_BlocksToTickQueue.Enqueue(new Vector3Int(x + 1, y, z));
            m_BlocksToTickQueue.Enqueue(new Vector3Int(x, y - 1, z));
            m_BlocksToTickQueue.Enqueue(new Vector3Int(x, y + 1, z));
            m_BlocksToTickQueue.Enqueue(new Vector3Int(x, y, z - 1));
            m_BlocksToTickQueue.Enqueue(new Vector3Int(x, y, z + 1));
        }

        // 把方块挂起到未来第 delayFrames 帧再 tick；挂起期间不进主队列，避免忙等占满 tick 配额
        public override void TickBlockLater(int x, int y, int z, int delayFrames)
        {
            if (delayFrames < 1)
            {
                delayFrames = 1;
            }

            int targetFrame = Time.frameCount + delayFrames;

            if (!m_DelayedTickQueue.TryGetValue(targetFrame, out HashSet<Vector3Int> blocks))
            {
                blocks = new HashSet<Vector3Int>();
                m_DelayedTickQueue.Add(targetFrame, blocks);
            }

            blocks.Add(new Vector3Int(x, y, z));
        }

        // 每帧开头调用：把到期（目标帧 <= 当前帧）的挂起方块放回主 tick 队列
        private void PromoteDelayedTicks()
        {
            if (m_DelayedTickQueue.Count == 0)
            {
                return;
            }

            int now = Time.frameCount;
            m_DueDelayedFramesCache.Clear();

            // 先收集到期帧号，避免遍历字典时直接删除
            foreach (KeyValuePair<int, HashSet<Vector3Int>> pair in m_DelayedTickQueue)
            {
                if (pair.Key <= now)
                {
                    m_DueDelayedFramesCache.Add(pair.Key);
                }
            }

            for (int i = 0; i < m_DueDelayedFramesCache.Count; i++)
            {
                int frame = m_DueDelayedFramesCache[i];

                foreach (Vector3Int pos in m_DelayedTickQueue[frame])
                {
                    m_BlocksToTickQueue.Enqueue(pos);
                }

                m_DelayedTickQueue.Remove(frame);
            }
        }
    }
}

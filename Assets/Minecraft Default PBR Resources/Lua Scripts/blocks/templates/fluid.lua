require "block"

local Vector3Int = CS.UnityEngine.Vector3Int
local unityTime = CS.UnityEngine.Time
local playerModification = CS.Minecraft.ModificationSource.PlayerAction
local quaternionIdentity = CS.UnityEngine.Quaternion.identity
local fluid = create_block_behaviour()

function fluid:init(world, block)
    fluid.base.init(self, world, block)

    self.air_name = "air"
    self.max_level = 7
    self.flow_delay_frames = 8
    self.levels = CS.System.Collections.Generic.Dictionary(Vector3Int, CS.System.Int32)()
    self.next_flow_frames = CS.System.Collections.Generic.Dictionary(Vector3Int, CS.System.Int32)()
end

function fluid:place(x, y, z)
    local key = Vector3Int(x, y, z)
    self.levels[key] = self.max_level
    self.next_flow_frames[key] = unityTime.frameCount + self.flow_delay_frames
end

function fluid:destroy(x, y, z)
    local key = Vector3Int(x, y, z)
    self.levels:Remove(key)
    self.next_flow_frames:Remove(key)
end

function fluid:set_fluid(x, y, z, rwAccessor, level)
    local block = rwAccessor:GetBlock(x, y, z)

    if not block then
        return
    end

    if block.InternalName == self.air_name then
        if rwAccessor:SetBlock(x, y, z, self:get_block_data(), quaternionIdentity, playerModification) then
            local key = Vector3Int(x, y, z)
            self.levels[key] = level
            self.next_flow_frames[key] = unityTime.frameCount + self.flow_delay_frames
        end

    elseif block.InternalName == self.InternalName then
        local key = Vector3Int(x, y, z)
        local exists, l = self.levels:TryGetValue(key)

        if not exists then
            self.levels[key] = self.max_level
            self.next_flow_frames[key] = unityTime.frameCount + self.flow_delay_frames
            self.world:TickBlockLater(x, y, z, self.flow_delay_frames)
        elseif l < level then
            self.levels[key] = level
            self.next_flow_frames[key] = unityTime.frameCount + self.flow_delay_frames
            self.world:TickBlockLater(x, y, z, self.flow_delay_frames)
        end
    end
end

function fluid:tick(x, y, z)
    local key = Vector3Int(x, y, z)
    local exists, level = self.levels:TryGetValue(key)

    if not exists then
        self.levels[key] = self.max_level
        level = self.max_level
    end

    local current_frame = unityTime.frameCount
    local has_next_frame, next_frame = self.next_flow_frames:TryGetValue(key)

    if not has_next_frame then
        next_frame = current_frame + self.flow_delay_frames
        self.next_flow_frames[key] = next_frame
    end

    if current_frame < next_frame then
        self.world:TickBlockLater(x, y, z, next_frame - current_frame)
        return
    end

    self.next_flow_frames[key] = current_frame + self.flow_delay_frames

    local rwAccessor = self.world.RWAccessor
    self:set_fluid(x, y - 1, z, rwAccessor, level) -- 可以无限向下流

    level = level - 1

    if level == 0 then
        return
    end

    self:set_fluid(x - 1, y, z, rwAccessor, level)
    self:set_fluid(x + 1, y, z, rwAccessor, level)
    self:set_fluid(x, y, z - 1, rwAccessor, level)
    self:set_fluid(x, y, z + 1, rwAccessor, level)
end

return fluid

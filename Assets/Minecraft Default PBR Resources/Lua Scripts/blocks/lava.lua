require "block"
require "blocks.tnt"
local fluid = require "blocks.templates.fluid"
lava = create_block_behaviour(fluid)

function lava:init(world, block)
    lava.base.init(self, world, block)

    self.tnt_name = "tnt"
    self.flow_delay_frames = 20
end

function lava:ignite_tnt_at(x, y, z, accessor)
    local block = accessor:GetBlock(x, y, z)

    if block and block.InternalName == self.tnt_name then
        tnt:click(x, y, z)
    end
end

function lava:ignite_adjacent_tnt(x, y, z)
    local accessor = self.world.RWAccessor

    self:ignite_tnt_at(x - 1, y, z, accessor)
    self:ignite_tnt_at(x + 1, y, z, accessor)
    self:ignite_tnt_at(x, y - 1, z, accessor)
    self:ignite_tnt_at(x, y + 1, z, accessor)
    self:ignite_tnt_at(x, y, z - 1, accessor)
    self:ignite_tnt_at(x, y, z + 1, accessor)
end

function lava:place(x, y, z)
    lava.base.place(self, x, y, z)
    self:ignite_adjacent_tnt(x, y, z)
end

function lava:tick(x, y, z)
    lava.base.tick(self, x, y, z)
    self:ignite_adjacent_tnt(x, y, z)
end

from BaseClasses import MultiWorld, Region, Entrance
from .Locations import location_table, KingdomTwoCrownsLocation

def create_regions(multiworld: MultiWorld, player: int):
    # 1. Create all base regions
    menu = Region("Menu", player, multiworld)
    island1 = Region("Island 1", player, multiworld)
    island2 = Region("Island 2", player, multiworld)
    island3 = Region("Island 3", player, multiworld)
    island4 = Region("Island 4", player, multiworld)
    island5 = Region("Island 5", player, multiworld)

    regions = {
        "Menu": menu,
        "Island 1": island1,
        "Island 2": island2,
        "Island 3": island3,
        "Island 4": island4,
        "Island 5": island5
    }

    # Add locations to regions
    for loc in location_table:
        region = regions.get(loc.region)
        if region:
            location = KingdomTwoCrownsLocation(player, loc.name, loc.id, region)
            # Ensure it is in region.locations explicitly just in case
            if location not in region.locations:
                region.locations.append(location)

    # 2. Add regions to world
    for region in regions.values():
        multiworld.regions.append(region)

    # 3. Create Entrances (Connections)
    menu.connect(island1, "Start Game")
    
    island1.connect(island2, "Sail to Island 2")
    island2.connect(island3, "Sail to Island 3")
    island3.connect(island4, "Sail to Island 4")
    island4.connect(island5, "Sail to Island 5")
    
    # In KTC you can sail backwards as well, but for logic we often just require
    # unlocking the ship on an island to access other islands. 
    # Proper logic connections will be built in Rules.py.

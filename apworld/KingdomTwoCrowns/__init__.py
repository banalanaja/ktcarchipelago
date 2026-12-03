import typing
from worlds.AutoWorld import World
from BaseClasses import Item, Tutorial, ItemClassification
from .Items import item_table, item_name_to_id
from .Locations import location_table, location_name_to_id
from .Options import KingdomTwoCrownsOptions
from .Regions import create_regions
from .Rules import set_rules

class KingdomTwoCrownsItem(Item):
    game: str = "Kingdom Two Crowns"

class KingdomTwoCrownsWorld(World):
    """
    Kingdom Two Crowns is a side-scrolling micro strategy game with a minimalist feel.
    Build your kingdom, explore the islands, discover new mounts and hermits, and
    defeat the Greed!
    """

    game = "Kingdom Two Crowns"
    topology_present = True

    item_name_to_id = item_name_to_id
    location_name_to_id = location_name_to_id
    options_dataclass = KingdomTwoCrownsOptions

    def create_items(self):
        # Programmatically exclude Cliff Portals from having progression items
        for i in range(1, 6):
            self.options.exclude_locations.value.add(f"Island {i} - Cliff Portal")

        # 1. Add all standard items to the pool
        item_pool = []
        for item in item_table:
            if item.classification == "progression":
                classification = ItemClassification.progression
            elif item.classification == "useful":
                classification = ItemClassification.useful
            else:
                classification = ItemClassification.filler
            ap_item = KingdomTwoCrownsItem(item.name, classification, item.id, self.player)
            item_pool.append(ap_item)

        # 2. Fill the remaining locations with filler items (Coins/Gems)
        total_locations = len(location_table)
        remaining_slots = total_locations - len(item_pool)
        
        for _ in range(remaining_slots):
            filler_item = KingdomTwoCrownsItem("Coin Pouch", ItemClassification.filler, 70099, self.player)
            item_pool.append(filler_item)

        self.multiworld.itempool += item_pool

    def create_regions(self):
        create_regions(self.multiworld, self.player)

    def set_rules(self):
        set_rules(self.multiworld, self.player)

        required_portals = self.options.required_portals.value

        def win_condition(state) -> bool:
            portals_destroyed = 0
            for i in range(1, 6):
                if state.can_reach(f"Island {i} - Dock Portal", "Location", self.player):
                    portals_destroyed += 1
                if state.can_reach(f"Island {i} - Cliff Portal", "Location", self.player):
                    portals_destroyed += 1
            return portals_destroyed >= required_portals

        self.multiworld.completion_condition[self.player] = lambda state: win_condition(state)

    def generate_basic(self):
        # We can place specific items in specific locations if needed (e.g., Victory item)
        pass

    def fill_slot_data(self) -> dict:
        return {
            "boat_uses": self.options.boat_uses.value
        }

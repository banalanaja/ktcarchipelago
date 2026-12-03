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
        # Cliff portals are checks in the client, but never receive progression
        # items. Archipelago may still place filler there.
        exclude_option = getattr(self.options, "exclude_locations", None)
        if exclude_option is not None:
            for i in range(1, 6):
                exclude_option.value.add(f"Island {i} - Cliff Portal")

        # Build the pool from the options instead of silently treating every
        # configuration as the default one.
        enabled_items = []
        for item in item_table:
            if item.name in {"Starter Horse"}:
                continue
            if item.name in {"Stone Technology", "Iron Technology"} and not self.options.shuffle_techs.value:
                continue
            if item.name in {"Stable Hermit", "Baker Hermit", "Ballista Hermit", "Berserker Hermit", "Brewery Hermit", "Horn Hermit"} and not self.options.randomize_hermits.value:
                continue
            if item.name in {"Standard Horse", "Draft Horse", "Wild Boar", "Warhorse", "Bear", "Lizard", "Unicorn", "Griffin", "Reindeer", "Undead Horse", "Sea Horse"} and not self.options.randomize_mounts.value:
                continue
            if item.classification == "trap":
                continue
            enabled_items.append(item)

        item_pool = []
        for item in enabled_items:
            if item.classification == "progression":
                classification = ItemClassification.progression
            elif item.classification == "useful":
                classification = ItemClassification.useful
            else:
                classification = ItemClassification.filler
            ap_item = KingdomTwoCrownsItem(item.name, classification, item.id, self.player)
            item_pool.append(ap_item)

        # Replace a deterministic percentage of filler slots with traps.
        excluded_locations = set(exclude_option.value) if exclude_option is not None else set()
        total_locations = len(location_table) - len(excluded_locations)
        remaining_slots = max(0, total_locations - len(item_pool))
        trap_items = [item for item in item_table if item.classification == "trap"]
        trap_count = min(remaining_slots, remaining_slots * self.options.trap_percentage.value // 100)
        for index in range(trap_count):
            trap = trap_items[index % len(trap_items)]
            item_pool.append(KingdomTwoCrownsItem(trap.name, ItemClassification.trap, trap.id, self.player))

        remaining_slots = max(0, total_locations - len(item_pool))
        for _ in range(remaining_slots):
            filler_item = KingdomTwoCrownsItem("Coin Pouch", ItemClassification.filler, 70099, self.player)
            item_pool.append(filler_item)

        self.multiworld.itempool += item_pool

    def create_regions(self):
        create_regions(self.multiworld, self.player)

    def set_rules(self):
        set_rules(self.multiworld, self.player, self.options)

        required_portals = self.options.required_portals.value

        def win_condition(state) -> bool:
            # Archipelago uses location reachability to validate a generated
            # playthrough. The runtime client sends ClientGoal only after the
            # corresponding portal checks are actually completed.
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
            "boat_uses": self.options.boat_uses.value,
            "required_portals": self.options.required_portals.value,
            "death_link": bool(self.options.death_link.value),
            "shuffle_techs": bool(self.options.shuffle_techs.value),
            "randomize_mounts": bool(self.options.randomize_mounts.value),
            "randomize_hermits": bool(self.options.randomize_hermits.value),
        }

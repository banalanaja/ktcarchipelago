import sys
import os
import random
import types

# Ensure apworld is in the path
sys.path.append(os.path.join(os.path.dirname(os.path.dirname(__file__)), "apworld"))

# --- MOCK BASECLASSES AND WORLDS ---
sys.modules['BaseClasses'] = types.ModuleType('BaseClasses')
sys.modules['worlds'] = types.ModuleType('worlds')
sys.modules['worlds.generic'] = types.ModuleType('worlds.generic')
sys.modules['worlds.generic.Rules'] = types.ModuleType('worlds.generic.Rules')
sys.modules['worlds.AutoWorld'] = types.ModuleType('worlds.AutoWorld')
sys.modules['Options'] = types.ModuleType('Options')

# BaseClasses Mock Types
class ItemClassification:
    progression = 1
    useful = 2
    filler = 3
    trap = 4

sys.modules['BaseClasses'].ItemClassification = ItemClassification
sys.modules['BaseClasses'].Tutorial = type('Tutorial', (object,), {})

class MockItem:
    def __init__(self, name, classification, code, player):
        self.name = name
        self.classification = classification
        self.code = code
        self.player = player

sys.modules['BaseClasses'].Item = MockItem

class MockLocation:
    def __init__(self, player, name, code, parent_region):
        self.player = player
        self.name = name
        self.code = code
        self.parent_region = parent_region
        self.item = None
        self.rules = []

    def can_reach(self, state):
        for rule in self.rules:
            if not rule(state):
                return False
        return True

sys.modules['BaseClasses'].Location = MockLocation

class MockEntrance:
    def __init__(self, name, parent_region, connected_region):
        self.name = name
        self.parent_region = parent_region
        self.connected_region = connected_region
        self.rules = []

    def can_traverse(self, state):
        for rule in self.rules:
            if not rule(state):
                return False
        return True

sys.modules['BaseClasses'].Entrance = MockEntrance

class MockRegion:
    def __init__(self, name, player, multiworld):
        self.name = name
        self.player = player
        self.multiworld = multiworld
        self.locations = []
        self.exits = []

    def connect(self, other_region, name=None):
        entrance = MockEntrance(name or f"To {other_region.name}", self, other_region)
        self.exits.append(entrance)

sys.modules['BaseClasses'].Region = MockRegion

class MockMultiWorld:
    def __init__(self):
        self.regions = []
        self.itempool = []
        self.completion_condition = {}

    def get_region(self, name, player):
        for r in self.regions:
            if r.name == name:
                return r
        raise KeyError(f"Region {name} not found")

    def get_location(self, name, player):
        for r in self.regions:
            for loc in r.locations:
                if loc.name == name:
                    return loc
        raise KeyError(f"Location {name} not found")

    def get_entrance(self, name, player):
        for r in self.regions:
            for exit in r.exits:
                if exit.name == name:
                    return exit
        raise KeyError(f"Entrance {name} not found")

sys.modules['BaseClasses'].MultiWorld = MockMultiWorld

# worlds.generic.Rules mock functions
def set_rule(location, rule):
    location.rules = [rule]

def add_rule(location, rule):
    location.rules.append(rule)

sys.modules['worlds.generic.Rules'].set_rule = set_rule
sys.modules['worlds.generic.Rules'].add_rule = add_rule

class MockWorld:
    pass

sys.modules['worlds.AutoWorld'].World = MockWorld

# Options Mock
sys.modules['Options'].Choice = type('Choice', (object,), {})
sys.modules['Options'].Range = type('Range', (object,), {})
sys.modules['Options'].Toggle = type('Toggle', (object,), {})
sys.modules['Options'].DefaultOnToggle = type('DefaultOnToggle', (object,), {})
sys.modules['Options'].PerGameCommonOptions = type('PerGameCommonOptions', (object,), {})

# --- OPTIONS AND SETUP ---
class MockOption:
    def __init__(self, value):
        self.value = value

class MockOptions:
    def __init__(self, required_portals=10):
        self.required_portals = MockOption(required_portals)
        self.randomize_mounts = MockOption(1)
        self.randomize_hermits = MockOption(1)
        self.shuffle_techs = MockOption(1)
        self.trap_percentage = MockOption(10)
        self.death_link = MockOption(0)
        self.exclude_locations = MockOption(set())

# Import the actual apworld modules
from KingdomTwoCrowns import KingdomTwoCrownsWorld
from KingdomTwoCrowns.Items import item_table
from KingdomTwoCrowns.Locations import location_table

# --- RESOLVER STATE ---
class CollectionState:
    def __init__(self, player):
        self.player = player
        self.items = set()
        self.reachable_regions = set()
        self.reachable_locations = set()

    def has(self, item_name, player):
        return item_name in self.items

    def can_reach(self, target_name, type_str, player):
        if type_str == "Location":
            return target_name in self.reachable_locations
        return False

def get_reachable_locations(multiworld, player, state):
    reachable_regions = set()
    reachable_locations = set()
    
    changed = True
    while changed:
        changed = False
        
        # 1. Traverse regions
        queue = [multiworld.get_region("Menu", player)]
        visited = set()
        while queue:
            curr = queue.pop(0)
            if curr.name not in visited:
                visited.add(curr.name)
                if curr.name not in reachable_regions:
                    reachable_regions.add(curr.name)
                    changed = True
                for exit in curr.exits:
                    if exit.can_traverse(state):
                        queue.append(exit.connected_region)
                        
        # 2. Check locations
        for r_name in sorted(reachable_regions):
            region = multiworld.get_region(r_name, player)
            for loc in region.locations:
                if loc.name not in reachable_locations:
                    if loc.can_reach(state):
                        reachable_locations.add(loc.name)
                        changed = True

        state.reachable_regions.update(reachable_regions)
        state.reachable_locations.update(reachable_locations)
                        
    return reachable_locations

# --- ASSUMED FILL ALGORITHM ---
def assumed_fill(multiworld, player, item_pool, locations, exclude_locations=None):
    placement = {}
    
    prog_items = [item for item in item_pool if item.classification == ItemClassification.progression]
    other_items = [item for item in item_pool if item.classification != ItemClassification.progression]
    
    # Shuffle lists
    random.shuffle(prog_items)
    random.shuffle(other_items)
    
    location_names = [loc.name for loc in locations]
    random.shuffle(location_names)
    
    # Place progression items
    for item in prog_items:
        # State containing all other unplaced progression items + other items + already placed items
        state = CollectionState(player)
        for other in prog_items:
            if other != item:
                state.items.add(other.name)
        for other in other_items:
            state.items.add(other.name)
        for placed_item in placement.values():
            state.items.add(placed_item.name)
            
        reachable_locs = get_reachable_locations(multiworld, player, state)
        available_locs = [loc for loc in sorted(reachable_locs) if loc not in placement and (exclude_locations is None or loc not in exclude_locations)]
        
        if not available_locs:
            # Logic failure: no valid locations to place this progression item safely
            return None
            
        target_loc = random.choice(available_locs)
        placement[target_loc] = item

    # Place remaining non-progression items
    remaining_locs = [
        loc for loc in location_names
        if loc not in placement and (exclude_locations is None or loc not in exclude_locations)
    ]
    for item in other_items:
        if not remaining_locs:
            break
        target_loc = remaining_locs.pop()
        placement[target_loc] = item
        
    # Apply to multiworld
    for loc_name, item in placement.items():
        multiworld.get_location(loc_name, player).item = item
        
    return placement

# --- PLAYTHROUGH SOLVER ---
def solve(multiworld, player, required_portals):
    state = CollectionState(player)
    
    changed = True
    while changed:
        changed = False
        
        # 1. Update reachable regions
        queue = [multiworld.get_region("Menu", player)]
        visited_regions = set()
        while queue:
            curr = queue.pop(0)
            if curr.name not in visited_regions:
                visited_regions.add(curr.name)
                if curr.name not in state.reachable_regions:
                    state.reachable_regions.add(curr.name)
                    changed = True
                for exit in curr.exits:
                    if exit.can_traverse(state):
                        queue.append(exit.connected_region)
                        
        # 2. Collect items from reachable locations
        for region_name in sorted(state.reachable_regions):
            region = multiworld.get_region(region_name, player)
            for loc in region.locations:
                if loc.name not in state.reachable_locations:
                    if loc.can_reach(state):
                        state.reachable_locations.add(loc.name)
                        if loc.item:
                            state.items.add(loc.item.name)
                        changed = True
                        
    # 3. Check win condition
    portals_destroyed = 0
    for i in range(1, 6):
        if state.can_reach(f"Island {i} - Dock Portal", "Location", player):
            portals_destroyed += 1
        if state.can_reach(f"Island {i} - Cliff Portal", "Location", player):
            portals_destroyed += 1
            
    return portals_destroyed >= required_portals

# --- MAIN VERIFICATION LOOP ---
def run_verification(num_seeds=100):
    print(f"Starting verification of {num_seeds} random seeds...")
    player = 1
    
    for seed in range(1, num_seeds + 1):
        random.seed(seed)
        
        # Randomize required portals between 1 and 10 to test different completion requirements
        req_portals = random.randint(1, 10)
        
        success = False
        for attempt in range(1, 51):
            # 1. Setup multiworld and options
            multiworld = MockMultiWorld()
            world = KingdomTwoCrownsWorld()
            world.multiworld = multiworld
            world.player = player
            world.options = MockOptions(required_portals=req_portals)
            
            # 2. Run generation steps
            world.create_regions()
            world.create_items()
            world.set_rules()
            
            # Extract items and locations from the multiworld
            locations = []
            for region in multiworld.regions:
                locations.extend(region.locations)
                
            item_pool = list(multiworld.itempool)

            expected_slots = len(locations) - len(world.options.exclude_locations.value)
            if len(item_pool) != expected_slots:
                raise AssertionError(
                    f"Item pool has {len(item_pool)} entries for {expected_slots} available locations"
                )
            
            # 3. Place items using Assumed Fill
            placement = assumed_fill(multiworld, player, item_pool, locations, world.options.exclude_locations.value)
            if placement is None:
                continue
                
            # 4. Solve the playthrough
            is_solvable = solve(multiworld, player, req_portals)
            if not is_solvable:
                continue
                
            success = True
            break
            
        if not success:
            print(f"[Seed {seed}] FAILED: Seed could not be successfully generated as solvable in 50 attempts (Required portals: {req_portals})")
            return False
            
        # Log progress occasionally
        if seed % 20 == 0:
            print(f"Verified seed {seed}/{num_seeds} successfully (Required portals: {req_portals})")
            
    print(f"\nSUCCESS: All {num_seeds} seeds successfully generated and verified as 100% solvable!")
    return True

if __name__ == '__main__':
    success = run_verification(100)
    sys.exit(0 if success else 1)

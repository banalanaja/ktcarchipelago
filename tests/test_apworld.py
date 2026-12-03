import sys
import os
import types

sys.path.append(os.path.join(os.path.dirname(os.path.dirname(__file__)), "apworld"))

# Mock BaseClasses and worlds.generic.Rules
sys.modules['BaseClasses'] = types.ModuleType('BaseClasses')
class MultiWorld: pass
sys.modules['BaseClasses'].MultiWorld = MultiWorld
sys.modules['BaseClasses'].Location = type('Location', (object,), {})
sys.modules['BaseClasses'].Item = type('Item', (object,), {})
sys.modules['BaseClasses'].Tutorial = type('Tutorial', (object,), {})
sys.modules['BaseClasses'].ItemClassification = type('ItemClassification', (object,), {'progression': 1, 'useful': 2, 'filler': 3})
sys.modules['BaseClasses'].Region = type('Region', (object,), {})
sys.modules['BaseClasses'].Entrance = type('Entrance', (object,), {})

sys.modules['worlds'] = types.ModuleType('worlds')
sys.modules['worlds.generic'] = types.ModuleType('worlds.generic')
sys.modules['worlds.generic.Rules'] = types.ModuleType('worlds.generic.Rules')
sys.modules['worlds.AutoWorld'] = types.ModuleType('worlds.AutoWorld')
sys.modules['worlds.AutoWorld'].World = type('World', (object,), {})

sys.modules['Options'] = types.ModuleType('Options')
sys.modules['Options'].Choice = type('Choice', (object,), {})
sys.modules['Options'].Range = type('Range', (object,), {})
sys.modules['Options'].Toggle = type('Toggle', (object,), {})
sys.modules['Options'].DefaultOnToggle = type('DefaultOnToggle', (object,), {})
sys.modules['Options'].PerGameCommonOptions = type('PerGameCommonOptions', (object,), {})

def set_rule(loc, func):
    func(DummyState())

def add_rule(loc, func):
    func(DummyState())

sys.modules['worlds.generic.Rules'].set_rule = set_rule
sys.modules['worlds.generic.Rules'].add_rule = add_rule

from KingdomTwoCrowns.Items import item_name_to_id
from KingdomTwoCrowns.Locations import location_name_to_id
from KingdomTwoCrowns.Rules import set_rules

class DummyState:
    def has(self, item, player):
        if item not in item_name_to_id:
            raise AssertionError(f"Item '{item}' referenced in rules does not exist in Items.py")
        return True

    def can_reach(self, target_name, type_str, player):
        return True

class DummyLocation:
    def __init__(self, name):
        self.name = name

class DummyRegion:
    def __init__(self, name):
        self.name = name
        self.locations = [DummyLocation(name + " loc")]

class DummyEntrance:
    def __init__(self, name):
        self.name = name

class DummyMultiWorld:
    def get_region(self, name, player):
        return DummyRegion(name)
    def get_location(self, name, player):
        if name not in location_name_to_id:
            raise AssertionError(f"Location '{name}' referenced in rules does not exist in Locations.py")
        return DummyLocation(name)
    def get_entrance(self, name, player):
        return DummyEntrance(name)

def main():
    mw = DummyMultiWorld()
    player = 1
    
    set_rules(mw, player)
    print("All tests passed successfully.")

if __name__ == '__main__':
    main()

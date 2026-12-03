from dataclasses import dataclass
from Options import Choice, Range, Toggle, DefaultOnToggle, PerGameCommonOptions

class RequiredPortalsToWin(Range):
    """How many total Greed Portals must be destroyed to win the game."""
    display_name = "Portals Required"
    range_start = 1
    range_end = 10
    default = 10

class RandomizeMounts(Toggle):
    """Whether Mounts should be randomized across the archipelago."""
    display_name = "Randomize Mounts"
    default = 1

class RandomizeHermits(Toggle):
    """Whether Hermits should be randomized across the archipelago."""
    display_name = "Randomize Hermits"
    default = 1

class ShuffleTechs(Toggle):
    """Whether Stone and Iron technologies should be shuffled."""
    display_name = "Shuffle Techs"
    default = 1

class TrapPercentage(Range):
    """Percentage of filler items that should be replaced with traps."""
    display_name = "Trap Percentage"
    range_start = 0
    range_end = 100
    default = 10

class DeathLink(Toggle):
    """When you die, everyone dies. The reverse is also true."""
    display_name = "Death Link"
    default = 0

class BoatUses(Range):
    """How many times a single boat can be used for travel before it breaks. 
    Set to 0 for unbreakable boat (infinite uses)."""
    display_name = "Boat Uses"
    range_start = 0
    range_end = 10
    default = 1

@dataclass
class KingdomTwoCrownsOptions(PerGameCommonOptions):
    required_portals: RequiredPortalsToWin
    randomize_mounts: RandomizeMounts
    randomize_hermits: RandomizeHermits
    shuffle_techs: ShuffleTechs
    trap_percentage: TrapPercentage
    death_link: DeathLink
    boat_uses: BoatUses

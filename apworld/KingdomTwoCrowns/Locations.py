from typing import Dict, List, NamedTuple
from BaseClasses import Location

class KingdomTwoCrownsLocation(Location):
    game: str = "Kingdom Two Crowns"

class KTCLocation(NamedTuple):
    name: str
    id: int
    region: str

# KTC Base ID (Offset by 1000 from items)
BASE_ID = 71000

location_table: List[KTCLocation] = [
    # Island 1
    KTCLocation("Island 1 - Vagrant Camp 1", BASE_ID + 102, "Island 1"),
    KTCLocation("Island 1 - Vagrant Camp 2", BASE_ID + 103, "Island 1"),
    KTCLocation("Island 1 - Statue of Archery", BASE_ID + 104, "Island 1"),
    KTCLocation("Island 1 - Griffin Spawn", BASE_ID + 105, "Island 1"),
    KTCLocation("Island 1 - Merchant Spawn", BASE_ID + 106, "Island 1"),
    KTCLocation("Island 1 - Dock Portal", BASE_ID + 107, "Island 1"),
    KTCLocation("Island 1 - Cliff Portal", BASE_ID + 108, "Island 1"),
    
    # Island 2
    KTCLocation("Island 2 - Stone Mine", BASE_ID + 201, "Island 2"),
    KTCLocation("Island 2 - Gem Chest 1", BASE_ID + 202, "Island 2"),
    KTCLocation("Island 2 - Gem Chest 2", BASE_ID + 203, "Island 2"),
    KTCLocation("Island 2 - Vagrant Camp 1", BASE_ID + 204, "Island 2"),
    KTCLocation("Island 2 - Vagrant Camp 2", BASE_ID + 205, "Island 2"),
    KTCLocation("Island 2 - Statue of Building", BASE_ID + 206, "Island 2"),
    KTCLocation("Island 2 - Hermit Shack", BASE_ID + 207, "Island 2"),
    KTCLocation("Island 2 - Mount Spawn", BASE_ID + 208, "Island 2"),
    KTCLocation("Island 2 - Dock Portal", BASE_ID + 209, "Island 2"),
    KTCLocation("Island 2 - Cliff Portal", BASE_ID + 210, "Island 2"),

    # Island 3
    KTCLocation("Island 3 - Gem Chest 1", BASE_ID + 301, "Island 3"),
    KTCLocation("Island 3 - Gem Chest 2", BASE_ID + 302, "Island 3"),
    KTCLocation("Island 3 - Vagrant Camp 1", BASE_ID + 303, "Island 3"),
    KTCLocation("Island 3 - Vagrant Camp 2", BASE_ID + 304, "Island 3"),
    KTCLocation("Island 3 - Statue of Scythe", BASE_ID + 305, "Island 3"),
    KTCLocation("Island 3 - Hermit Shack", BASE_ID + 306, "Island 3"),
    KTCLocation("Island 3 - Mount Spawn", BASE_ID + 307, "Island 3"),
    KTCLocation("Island 3 - Dock Portal", BASE_ID + 308, "Island 3"),
    KTCLocation("Island 3 - Cliff Portal", BASE_ID + 309, "Island 3"),

    # Island 4
    KTCLocation("Island 4 - Iron Mine", BASE_ID + 401, "Island 4"),
    KTCLocation("Island 4 - Gem Chest 1", BASE_ID + 402, "Island 4"),
    KTCLocation("Island 4 - Gem Chest 2", BASE_ID + 403, "Island 4"),
    KTCLocation("Island 4 - Vagrant Camp 1", BASE_ID + 404, "Island 4"),
    KTCLocation("Island 4 - Vagrant Camp 2", BASE_ID + 405, "Island 4"),
    KTCLocation("Island 4 - Hermit Shack", BASE_ID + 406, "Island 4"),
    KTCLocation("Island 4 - Mount Spawn", BASE_ID + 407, "Island 4"),
    KTCLocation("Island 4 - Dock Portal", BASE_ID + 408, "Island 4"),
    KTCLocation("Island 4 - Cliff Portal", BASE_ID + 409, "Island 4"),

    # Island 5
    KTCLocation("Island 5 - Gem Chest 1", BASE_ID + 501, "Island 5"),
    KTCLocation("Island 5 - Gem Chest 2", BASE_ID + 502, "Island 5"),
    KTCLocation("Island 5 - Vagrant Camp 1", BASE_ID + 503, "Island 5"),
    KTCLocation("Island 5 - Vagrant Camp 2", BASE_ID + 504, "Island 5"),
    KTCLocation("Island 5 - Statue of Knights", BASE_ID + 505, "Island 5"),
    KTCLocation("Island 5 - Hermit Shack", BASE_ID + 506, "Island 5"),
    KTCLocation("Island 5 - Mount Spawn", BASE_ID + 507, "Island 5"),
    KTCLocation("Island 5 - Dock Portal", BASE_ID + 508, "Island 5"),
    KTCLocation("Island 5 - Cliff Portal", BASE_ID + 509, "Island 5"),
]

location_name_to_id: Dict[str, int] = {loc.name: loc.id for loc in location_table}

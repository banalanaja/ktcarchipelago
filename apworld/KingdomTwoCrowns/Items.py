from typing import Dict, List, NamedTuple

class KTCItem(NamedTuple):
    name: str
    id: int
    classification: str # "progression", "useful", "filler"
    max_qty: int = 1

# KTC Base ID
BASE_ID = 70000

item_table: List[KTCItem] = [
    # Core Tech (Progression)
    KTCItem("Stone Technology", BASE_ID + 2, "progression"),
    KTCItem("Iron Technology", BASE_ID + 3, "progression"),
    KTCItem("Bomb Blueprint", BASE_ID + 40, "progression"),
    
    # Mounts (Useful)
    KTCItem("Standard Horse", BASE_ID + 4, "useful"),
    KTCItem("Starter Horse", BASE_ID + 5, "useful"),
    KTCItem("Draft Horse", BASE_ID + 6, "useful"),
    KTCItem("Wild Boar", BASE_ID + 7, "useful"),
    KTCItem("Warhorse", BASE_ID + 8, "useful"),
    KTCItem("Bear", BASE_ID + 9, "useful"),
    KTCItem("Lizard", BASE_ID + 10, "useful"),
    KTCItem("Unicorn", BASE_ID + 11, "useful"),
    KTCItem("Griffin", BASE_ID + 12, "useful"),
    KTCItem("Reindeer", BASE_ID + 13, "useful"),
    KTCItem("Undead Horse", BASE_ID + 14, "useful"),
    KTCItem("Sea Horse", BASE_ID + 15, "useful"),

    # Hermits (Progression)
    KTCItem("Stable Hermit", BASE_ID + 16, "progression"),
    KTCItem("Baker Hermit", BASE_ID + 17, "progression"),
    KTCItem("Ballista Hermit", BASE_ID + 18, "progression"),
    KTCItem("Berserker Hermit", BASE_ID + 19, "progression"),
    KTCItem("Brewery Hermit", BASE_ID + 20, "progression"),
    KTCItem("Horn Hermit", BASE_ID + 21, "progression"),

    # Statues (Useful)
    KTCItem("Statue of Archery", BASE_ID + 22, "useful"),
    KTCItem("Statue of Building", BASE_ID + 23, "useful"),
    KTCItem("Statue of Scythe", BASE_ID + 24, "useful"),
    KTCItem("Statue of Knights", BASE_ID + 25, "useful"),

    # Island Tickets (Progression)
    KTCItem("Island 2 Ticket", BASE_ID + 50, "progression"),
    KTCItem("Island 3 Ticket", BASE_ID + 51, "progression"),
    KTCItem("Island 4 Ticket", BASE_ID + 52, "progression"),
    KTCItem("Island 5 Ticket", BASE_ID + 53, "progression"),

    # Traps
    KTCItem("Winter Trap", BASE_ID + 80, "trap"),
    KTCItem("Greed Attack Trap", BASE_ID + 81, "trap"),
    KTCItem("Wild Boar Trap", BASE_ID + 82, "trap"),

    # Filler Items
    KTCItem("Coin Pouch", BASE_ID + 99, "filler", max_qty=999),
    KTCItem("Gem Bag", BASE_ID + 100, "filler", max_qty=999),
]

item_name_to_id: Dict[str, int] = {item.name: item.id for item in item_table}

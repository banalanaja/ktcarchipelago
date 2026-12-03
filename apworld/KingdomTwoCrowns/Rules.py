from BaseClasses import MultiWorld
from worlds.generic.Rules import set_rule, add_rule

def set_rules(multiworld: MultiWorld, player: int):
    # --- ISLAND ACCESS RULES ---
    # For now, islands are sequentially unlocked.
    # We assume players can sail to the next island if they have reached the previous one.
    # Require Island X Ticket to access locations on Island X.
    for i in range(2, 6):
        ticket_name = f"Island {i} Ticket"
        entrance = multiworld.get_entrance(f"Sail to Island {i}", player)
        set_rule(entrance, lambda state, ticket=ticket_name: state.has(ticket, player))
    
    # --- LOCATION RULES ---
    # Island 2 Stone Mine is always accessible once on Island 2.
    
    # Island 4 Iron Mine requires Stone Technology to upgrade the camp enough to buy it
    add_rule(multiworld.get_location("Island 4 - Iron Mine", player), lambda state: state.has("Stone Technology", player))
    
    # Destroying Portals requires military upgrades
    for i in range(1, 6):
        dock_portal_name = f"Island {i} - Dock Portal"
        
        # Cliff Portals (Game winning portals) require Knights (Iron Tech) and bombs
        cliff_portal_name = f"Island {i} - Cliff Portal"
        try:
            cliff_portal = multiworld.get_location(cliff_portal_name, player)
            add_rule(cliff_portal, lambda state: state.has("Iron Technology", player) and state.has("Bomb Blueprint", player))
        except KeyError:
            pass


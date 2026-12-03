from BaseClasses import MultiWorld
from worlds.generic.Rules import set_rule, add_rule

def set_rules(multiworld: MultiWorld, player: int, options=None):
    # Keep island order aligned with the vanilla boat route. This uses the
    # previous island's dock check as the AP representation of a completed
    # departure and avoids inventing a ticket the client cannot enforce.
    for island in range(2, 6):
        entrance = multiworld.get_entrance(f"Sail to Island {island}", player)
        previous_dock = f"Island {island - 1} - Dock Portal"
        set_rule(entrance, lambda state, dock=previous_dock: state.can_reach(dock, "Location", player))

    # Island travel follows the vanilla boat flow. The client does not expose a
    # stable travel hook for synthetic tickets, so the AP world must not create
    # ticket requirements that the game cannot enforce.
    
    # Island 4 Iron Mine requires Stone Technology to upgrade the camp enough to buy it
    techs_shuffled = options is None or bool(options.shuffle_techs.value)
    if techs_shuffled:
        add_rule(
            multiworld.get_location("Island 4 - Iron Mine", player),
            lambda state: state.has("Stone Technology", player),
        )
    
    # Destroying Portals requires military upgrades
    for i in range(1, 6):
        dock_portal_name = f"Island {i} - Dock Portal"
        
        # Cliff portals require the same military progression enforced by the
        # client before a destruction check is sent.
        cliff_portal_name = f"Island {i} - Cliff Portal"
        try:
            cliff_portal = multiworld.get_location(cliff_portal_name, player)
            if techs_shuffled:
                add_rule(cliff_portal, lambda state: state.has("Iron Technology", player) and state.has("Bomb Blueprint", player))
            else:
                add_rule(cliff_portal, lambda state: state.has("Bomb Blueprint", player))
        except KeyError:
            pass


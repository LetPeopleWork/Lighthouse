"""Plans the small set of Objectives the ADO demo board holds above its Epics, add-only and idempotent.

The nightly updater creates these Objectives once, then fills each one with a few existing Epics that have no parent yet.
Nothing here talks to Azure DevOps: the updater reads the board, hands the facts in, and carries out the plan it gets back.
"""

OBJECTIVE_TITLE_PREFIX = "Demo Objective"

# Only Epics this updater made itself are linked. The same project holds hand-made Epics that the live connector
# tests read, and giving one of those a parent could change what such a test sees.
GENERATED_EPIC_TITLE_PREFIX = "Auto-Generated Epic"

OBJECTIVE_TITLES = [
    f"{OBJECTIVE_TITLE_PREFIX}: Return to the Moon",
    f"{OBJECTIVE_TITLE_PREFIX}: Settle Mars",
    f"{OBJECTIVE_TITLE_PREFIX}: Lunar Gateway",
]

# The last Objective stays empty on purpose, so the board also shows an Objective that nothing feeds yet.
EPICS_PER_OBJECTIVE = {
    OBJECTIVE_TITLES[0]: 3,
    OBJECTIVE_TITLES[1]: 2,
    OBJECTIVE_TITLES[2]: 0,
}


def titles_to_create(existing_titles):
    """The fixed Objective titles no item on the board carries yet, in their fixed order."""
    existing = set(existing_titles)
    return [title for title in OBJECTIVE_TITLES if title not in existing]


def linkable_epics(epics_without_parent):
    """Ids of the parentless Epics this updater generated, newest first.

    epics_without_parent: {epic_id: title} of the Epics that name no parent.
    """
    generated = [epic_id for epic_id, title in epics_without_parent.items() if title.startswith(GENERATED_EPIC_TITLE_PREFIX)]
    return sorted(generated, reverse=True)


def parent_links_to_add(objectives, epics_by_objective, epics_without_parent):
    """Which Epic to link under which Objective, as (epic_id, objective_id) pairs.

    objectives: {title: id} of the Objectives that exist now.
    epics_by_objective: {objective_id: number of Epics it holds now}.
    epics_without_parent: ids of Epics that name no parent, in the order to use them (see linkable_epics); Epics
    with a parent are never handed in, so a parent is never changed.
    Each Objective is filled up to its fixed number of Epics and no further, so a second run adds nothing.
    """
    remaining = list(epics_without_parent)
    links = []
    for title in OBJECTIVE_TITLES:
        objective_id = objectives.get(title)
        if objective_id is None:
            continue
        missing = EPICS_PER_OBJECTIVE[title] - epics_by_objective.get(objective_id, 0)
        while missing > 0 and remaining:
            links.append((remaining.pop(0), objective_id))
            missing -= 1
    return links

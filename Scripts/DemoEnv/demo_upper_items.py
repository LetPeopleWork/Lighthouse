"""Plans the small set of items the demo boards hold above their Features, add-only and idempotent.

The nightly updaters create these items once, then fill each one with a few existing items that have no parent yet.
Nothing here talks to a tracker: the updaters read the board, hand the facts in, and carry out the plan they get back.
"""

UPPER_ITEM_TITLE_PREFIX = "Demo Objective"

UPPER_ITEM_TITLES = [
    f"{UPPER_ITEM_TITLE_PREFIX}: Return to the Moon",
    f"{UPPER_ITEM_TITLE_PREFIX}: Settle Mars",
    f"{UPPER_ITEM_TITLE_PREFIX}: Lunar Gateway",
]

# The last title stays empty on purpose, so a board also shows an item above the Features that nothing feeds yet.
CHILDREN_PER_UPPER_ITEM = {
    UPPER_ITEM_TITLES[0]: 3,
    UPPER_ITEM_TITLES[1]: 2,
    UPPER_ITEM_TITLES[2]: 0,
}


def titles_to_create(existing_titles):
    """The fixed titles no item on the board carries yet, in their fixed order."""
    existing = set(existing_titles)
    return [title for title in UPPER_ITEM_TITLES if title not in existing]


def parent_links_to_add(upper_items, children_by_upper, candidates_without_parent):
    """Which child to link to which upper item, as (child_id, upper_id) pairs.

    upper_items: {title: id} of the items above the Features that exist now.
    children_by_upper: {upper_id: number of children it holds now}.
    candidates_without_parent: ids of existing items one level down that name no parent; ones with a parent are never
    handed in, so a parent is never changed.
    Each upper item is filled up to its fixed number of children and no further, so a second run adds nothing.
    """
    remaining = sorted(candidates_without_parent, key=str)
    links = []
    for title in UPPER_ITEM_TITLES:
        upper_id = upper_items.get(title)
        if upper_id is None:
            continue
        missing = CHILDREN_PER_UPPER_ITEM[title] - children_by_upper.get(upper_id, 0)
        while missing > 0 and remaining:
            links.append((remaining.pop(0), upper_id))
            missing -= 1
    return links


def jira_type_above(issue_types, type_name="Epic"):
    """The name of the issue type one hierarchy level above the named one, or None when the site has none.

    issue_types: the project's issue types as Jira lists them, each with "name" and "hierarchyLevel".
    """
    level = next((t.get("hierarchyLevel") for t in issue_types if t.get("name") == type_name), None)
    if level is None:
        return None
    above = [t["name"] for t in issue_types if t.get("hierarchyLevel") == level + 1]
    return sorted(above)[0] if above else None

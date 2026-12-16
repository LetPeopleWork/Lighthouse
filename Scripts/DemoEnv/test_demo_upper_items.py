from demo_upper_items import OBJECTIVE_TITLES, linkable_epics, parent_links_to_add, titles_to_create


def test_only_generated_epics_are_linkable_newest_first():
    epics = {
        1: "Instantaneous data synchronization",
        840: "Some Other Epic",
        6001: "Auto-Generated Epic 2026-12-01 #1",
        6500: "Auto-Generated Epic 2026-12-10 #1",
    }

    assert linkable_epics(epics) == [6500, 6001]


def test_an_empty_board_gets_every_objective_in_fixed_order():
    assert titles_to_create([]) == OBJECTIVE_TITLES


def test_only_the_missing_objectives_are_created():
    assert titles_to_create([OBJECTIVE_TITLES[1], "Auto-Generated Epic 2026-01-01 #1"]) == [OBJECTIVE_TITLES[0], OBJECTIVE_TITLES[2]]


def test_a_full_board_creates_nothing():
    assert titles_to_create(OBJECTIVE_TITLES) == []


def test_the_first_two_objectives_get_three_and_two_epics_and_the_third_none():
    objectives = {t: i for i, t in zip([100, 200, 300], OBJECTIVE_TITLES)}

    links = parent_links_to_add(objectives, {}, [6, 5, 4, 3, 2, 1])

    assert links == [(6, 100), (5, 100), (4, 100), (3, 200), (2, 200)]


def test_a_second_run_adds_nothing_when_the_objectives_are_full():
    objectives = {t: i for i, t in zip([100, 200, 300], OBJECTIVE_TITLES)}

    assert parent_links_to_add(objectives, {100: 3, 200: 2, 300: 0}, [6, 7]) == []


def test_an_objective_short_of_epics_gets_only_the_missing_ones():
    assert parent_links_to_add({OBJECTIVE_TITLES[0]: 100}, {100: 2}, [11, 12]) == [(11, 100)]


def test_fewer_parentless_epics_than_needed_links_what_exists():
    objectives = {t: i for i, t in zip([100, 200, 300], OBJECTIVE_TITLES)}

    assert parent_links_to_add(objectives, {}, [1, 2]) == [(1, 100), (2, 100)]


def test_an_objective_not_created_yet_receives_no_epics():
    assert parent_links_to_add({}, {}, [1, 2, 3]) == []

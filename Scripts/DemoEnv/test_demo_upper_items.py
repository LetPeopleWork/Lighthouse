import unittest

from demo_upper_items import (
    UPPER_ITEM_TITLES,
    jira_type_above,
    parent_links_to_add,
    titles_to_create,
)


class TitlesToCreate(unittest.TestCase):
    def test_an_empty_board_gets_every_fixed_title(self):
        self.assertEqual(titles_to_create([]), UPPER_ITEM_TITLES)

    def test_a_title_already_on_the_board_is_not_created_again(self):
        self.assertEqual(titles_to_create([UPPER_ITEM_TITLES[0], "Something else"]), UPPER_ITEM_TITLES[1:])


class ParentLinksToAdd(unittest.TestCase):
    def test_each_upper_item_is_filled_up_to_its_number_of_children_and_the_last_stays_empty(self):
        uppers = {UPPER_ITEM_TITLES[0]: 100, UPPER_ITEM_TITLES[1]: 101, UPPER_ITEM_TITLES[2]: 102}

        links = parent_links_to_add(uppers, {}, [5, 3, 9, 1, 7, 8])

        self.assertEqual(links, [(1, 100), (3, 100), (5, 100), (7, 101), (8, 101)])

    def test_a_second_run_over_full_upper_items_adds_nothing(self):
        uppers = {UPPER_ITEM_TITLES[0]: 100, UPPER_ITEM_TITLES[1]: 101}

        self.assertEqual(parent_links_to_add(uppers, {100: 3, 101: 2}, [11, 12]), [])

    def test_an_upper_item_short_of_children_gets_only_the_missing_ones(self):
        uppers = {UPPER_ITEM_TITLES[0]: 100}

        self.assertEqual(parent_links_to_add(uppers, {100: 2}, [11, 12]), [(11, 100)])


class JiraTypeAbove(unittest.TestCase):
    def test_the_type_one_level_above_Epic_is_found(self):
        types = [{"name": "Story", "hierarchyLevel": 0}, {"name": "Epic", "hierarchyLevel": 1}, {"name": "Initiative", "hierarchyLevel": 2}]

        self.assertEqual(jira_type_above(types), "Initiative")

    def test_a_site_without_a_type_above_Epic_answers_none(self):
        types = [{"name": "Story", "hierarchyLevel": 0}, {"name": "Epic", "hierarchyLevel": 1}]

        self.assertIsNone(jira_type_above(types))


if __name__ == "__main__":
    unittest.main()

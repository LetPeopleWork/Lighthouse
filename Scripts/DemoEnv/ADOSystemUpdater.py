import requests
import base64
import argparse
from datetime import datetime, timezone
import random
import sys

from demo_upper_items import UPPER_ITEM_TITLE_PREFIX, parent_links_to_add, titles_to_create

# --- Configuration ---
organization_url = "https://dev.azure.com/LetPeopleWork"
project_name = "Lighthouse Demo"
# The items above the Features sit on the project's root area, so no Portfolio query on an area below picks them up.
upper_item_area_path = "Lighthouse Demo"

# --- Parse token ---
parser = argparse.ArgumentParser()
parser.add_argument(
    "personal_access_token", type=str, nargs="?", default="", help="Azure DevOps Personal Access Token"
)
parser.add_argument(
    "--dry-run", action="store_true", help="Print what would be created or changed, and change nothing. Runs without a token too."
)
args = parser.parse_args()
dry_run = args.dry_run
has_token = bool(args.personal_access_token)

if not has_token and not dry_run:
    print("❌ No Azure DevOps token was given, so nothing can be read or changed. Pass the token as the first argument, or add --dry-run to see the plan without one.")
    sys.exit(2)

token_bytes = f":{args.personal_access_token}".encode("ascii")
base64_encoded_token = base64.b64encode(token_bytes).decode("ascii")

# Different content types for different operations
query_headers = {
    "Authorization": f"Basic {base64_encoded_token}",
}

patch_headers = {
    "Content-Type": "application/json-patch+json",
    "Authorization": f"Basic {base64_encoded_token}",
}

# --- Area Path Targets ---
area_path_targets = {
    "Lighthouse Demo\\Binary Blazers": [2, 0, 0, 5, 1, 3, 2, 4, 0, 0, 1, 1, 2, 4, 0, 0, 0, 1, 0, 1, 2, 0, 0, 1, 0, 2, 0, 1, 2, 0, 0],
    "Lighthouse Demo\\Cyber Sultans": [1, 0, 0, 4, 2, 3, 1, 5, 0, 0, 2, 1, 3, 5, 0, 0, 0, 2, 0, 2, 3, 0, 1, 3, 0, 1, 0, 2, 3, 0, 0],
    "Lighthouse Demo\\Mavericks": [2, 1, 0, 4, 3, 2, 2, 4, 0, 0, 1, 1, 3, 4, 0, 0, 0, 2, 0, 2, 3, 0, 1, 0, 1, 0, 0, 1, 3, 0, 0],
    "Lighthouse Demo\\Tech Eagles": [0, 2, 0, 4, 1, 3, 2, 4, 0, 0, 1, 1, 2, 4, 0, 0, 0, 1, 0, 1, 2, 0, 0, 1, 2, 0, 0, 1, 2, 0, 0],
    "Lighthouse Demo\\Portfolio": [0, 0, 0, 1, 0, 1, 0, 1, 0, 0, 0, 0, 1, 1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1, 0, 0]
}

today = datetime.now(timezone.utc)
today_index = today.day - 1
formatted_date = today.strftime("%Y-%m-%dT%H:%M:%S.%fZ")
display_date = today.strftime("%Y-%m-%d")

print(f"🔄 Running ADO System Updater on {display_date} (day index: {today_index})")


def create_work_item(title, area_path, work_item_type):
    fields = [
        {"op": "add", "path": "/fields/System.Title", "value": title},
        {"op": "add", "path": "/fields/System.AreaPath", "value": area_path},
        {"op": "add", "path": "/fields/System.State", "value": "New"},
    ]
    if dry_run:
        print(f"🔍 [DRY-RUN] Would create {work_item_type} '{title}' in {area_path}")
        return None
    response = requests.post(
        f"{organization_url}/{project_name}/_apis/wit/workitems/${work_item_type}?api-version=6.0",
        headers=patch_headers,
        json=fields,
    )
    if response.status_code in [200, 201]:
        item = response.json()
        print(f"✅ Created {work_item_type} {item['id']} - {title}")
        return item["id"]
    else:
        print(
            f"❌ Failed to create {work_item_type}: {response.status_code} - {response.text}"
        )
        return None


def query_work_items(state, area_path, title_prefix, work_item_type):
    print(f"🔍 Querying {work_item_type}s in '{state}' state for {area_path}")
    if not has_token:
        print("🔍 [DRY-RUN] No token, so the board is read as empty")
        return []
    wiql = {
        "query": f"""
        SELECT [System.Id]
        FROM WorkItems
        WHERE [System.TeamProject] = '{project_name}'
          AND [System.WorkItemType] = '{work_item_type}'
          AND [System.State] = '{state}'
          AND [System.AreaPath] = '{area_path}'
          AND [System.Title] CONTAINS '{title_prefix}'
        """
    }

    response = requests.post(
        f"{organization_url}/{project_name}/_apis/wit/wiql?api-version=6.0",
        headers=query_headers,
        json=wiql,
    )
    if response.status_code != 200:
        print(f"❌ WIQL query failed: {response.status_code} - {response.text}")
        return []
    results = [item["id"] for item in response.json().get("workItems", [])]
    print(f"📊 Found {len(results)} {work_item_type}(s) in '{state}' state")
    return results


def update_work_item_state(work_item_id, new_state):
    payload = [{"op": "add", "path": "/fields/System.State", "value": new_state}]
    if dry_run:
        print(f"🔍 [DRY-RUN] Would update work item {work_item_id} to '{new_state}'")
        return
    response = requests.patch(
        f"{organization_url}/_apis/wit/workitems/{work_item_id}?api-version=6.0",
        headers=patch_headers,
        json=payload,
    )
    if response.status_code == 200:
        print(f"➡️ Updated Work item {work_item_id} → {new_state}")
    else:
        print(
            f"❌ Failed to update {work_item_id}: {response.status_code} - {response.text}"
        )


# --- Main loop ---
for area_path, throughput_pattern in area_path_targets.items():
    throughput = throughput_pattern[today_index]
    is_portfolio = "Portfolio" in area_path
    work_item_type = "Epic" if is_portfolio else "User Story"
    title_prefix = "Auto-Generated Epic" if is_portfolio else "Auto-Generated"

    print(f"\n📂 Processing area path: {area_path}")
    print(f"📊 Target throughput for today: {throughput} {work_item_type}(s)")

    # 1. Create items in "New"
    print(f"🆕 Creating {throughput} new {work_item_type}(s)")
    for i in range(throughput):
        title = f"{title_prefix} {display_date} #{i + 1}"
        create_work_item(title, area_path, work_item_type)

    # 2. Move some "New" to "Active"
    new_items = query_work_items("New", area_path, title_prefix, work_item_type)

    random_count = random.randint(0, len(new_items))
    to_activate = random.sample(new_items, random_count)
    print(f"🔄 Moving {len(to_activate)}/{len(new_items)} {work_item_type}(s) from 'New' to 'Active'")

    for item_id in to_activate:
        update_work_item_state(item_id, "Active")

    # 3. Move some "Active" to "Closed"
    active_items = query_work_items("Active", area_path, title_prefix, work_item_type)
    random_count = random.randint(0, len(active_items))
    to_close = random.sample(active_items, random_count)
    print(f"✅ Moving {len(to_close)}/{len(active_items)} {work_item_type}(s) from 'Active' to 'Closed'")

    for item_id in to_close:
        update_work_item_state(item_id, "Closed")



# --- Items above the Features (add-only) ---
def run_wiql(query):
    if not has_token:
        return []
    response = requests.post(
        f"{organization_url}/{project_name}/_apis/wit/wiql?api-version=6.0",
        headers=query_headers,
        json={"query": query},
    )
    if response.status_code != 200:
        print(f"❌ WIQL query failed: {response.status_code} - {response.text}")
        return []
    return [item["id"] for item in response.json().get("workItems", [])]


def read_work_items(ids):
    items = []
    for start in range(0, len(ids), 200):
        chunk = ",".join(str(item_id) for item_id in ids[start:start + 200])
        response = requests.get(
            f"{organization_url}/{project_name}/_apis/wit/workitems?ids={chunk}&$expand=relations&api-version=6.0",
            headers=query_headers,
        )
        if response.status_code != 200:
            print(f"❌ Reading work items failed: {response.status_code} - {response.text}")
            return []
        items.extend(response.json().get("value", []))
    return items


def relations_of(item, relation):
    return [link for link in item.get("relations") or [] if link.get("rel") == relation]


def link_to_parent(child_id, parent_id):
    if dry_run:
        print(f"🔍 [DRY-RUN] Would make {parent_id} the parent of Feature {child_id}")
        return
    payload = [{
        "op": "add",
        "path": "/relations/-",
        "value": {"rel": "System.LinkTypes.Hierarchy-Reverse", "url": f"{organization_url}/_apis/wit/workItems/{parent_id}"},
    }]
    response = requests.patch(
        f"{organization_url}/_apis/wit/workitems/{child_id}?api-version=6.0",
        headers=patch_headers,
        json=payload,
    )
    if response.status_code == 200:
        print(f"🔗 Feature {child_id} now sits under Epic {parent_id}")
    else:
        print(f"❌ Failed to link Feature {child_id} to {parent_id}: {response.status_code} - {response.text}")


def add_items_above_the_features():
    print(f"\n🏔️ Keeping the Epics above the Features (titles starting '{UPPER_ITEM_TITLE_PREFIX}')")
    upper_ids = run_wiql(f"""
        SELECT [System.Id] FROM WorkItems
        WHERE [System.TeamProject] = '{project_name}'
          AND [System.WorkItemType] = 'Epic'
          AND [System.Title] CONTAINS '{UPPER_ITEM_TITLE_PREFIX}'
        """)
    uppers = read_work_items(upper_ids) if upper_ids else []

    for title in titles_to_create([item["fields"]["System.Title"] for item in uppers]):
        create_work_item(title, upper_item_area_path, "Epic")

    if not dry_run and has_token:
        upper_ids = run_wiql(f"""
            SELECT [System.Id] FROM WorkItems
            WHERE [System.TeamProject] = '{project_name}'
              AND [System.WorkItemType] = 'Epic'
              AND [System.Title] CONTAINS '{UPPER_ITEM_TITLE_PREFIX}'
            """)
        uppers = read_work_items(upper_ids) if upper_ids else []

    upper_by_title = {item["fields"]["System.Title"]: item["id"] for item in uppers}
    children_by_upper = {item["id"]: len(relations_of(item, "System.LinkTypes.Hierarchy-Forward")) for item in uppers}

    feature_ids = run_wiql(f"""
        SELECT [System.Id] FROM WorkItems
        WHERE [System.TeamProject] = '{project_name}'
          AND [System.WorkItemType] = 'Feature'
          AND [System.State] <> 'Removed'
        """)
    features = read_work_items(feature_ids) if feature_ids else []
    without_parent = [item["id"] for item in features if not relations_of(item, "System.LinkTypes.Hierarchy-Reverse")]
    print(f"📊 {len(upper_by_title)} Epic(s) above the Features exist; {len(without_parent)} of {len(features)} Feature(s) have no parent")

    for child_id, parent_id in parent_links_to_add(upper_by_title, children_by_upper, without_parent):
        link_to_parent(child_id, parent_id)


add_items_above_the_features()

print("\n🏁 ADO System Update complete!")

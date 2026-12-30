#!/usr/bin/env bash
# --------------------------------------------------------------------
#  Bash version of the PowerShell script that creates .user files
#  for all *.csproj files, pointing to a selected Beat Saber
#  installation directory.
# --------------------------------------------------------------------


# --------------------------------------------------------------------
#  1) List of Beat Saber installation folders
# --------------------------------------------------------------------
# Use either backslashes (escaped) or forward slashes – both are fine.
versions=(
  "/home/hardcpp/BSManager/BSInstances/1.47.0/"
  "/home/hardcpp/BSManager/BSInstances/1.44.1/"
  "/home/hardcpp/BSManager/BSInstances/1.43.0/"
  "/home/hardcpp/BSManager/BSInstances/1.42.3/"
  "/home/hardcpp/BSManager/BSInstances/1.42.0/"
  "/home/hardcpp/BSManager/BSInstances/1.40.8/"
)

# --------------------------------------------------------------------
#  2) Show the list to the user
# --------------------------------------------------------------------
echo "----------------VERSION----------------"
for i in "${!versions[@]}"; do
  printf "%d. %s\n" $((i + 1)) "${versions[$i]}"
done
echo "----------------------------------------"

# --------------------------------------------------------------------
#  3) Ask the user to pick a version
# --------------------------------------------------------------------
read -rp "Version: " choice
# Bash arrays are 0‑based – subtract 1 from the human‑friendly number
((choice--))
if (( choice < 0 || choice >= ${#versions[@]} )); then
  echo "Error: invalid choice." >&2
  exit 1
fi
selected_dir="${versions[$choice]}"
echo "You selected: $selected_dir"

# --------------------------------------------------------------------
#  4) Find all *.csproj files (recursively)
# --------------------------------------------------------------------
# Using find because `ls -R` or globbing would drop directories with
# spaces or special characters.  The result is stored in an array.
mapfile -t csproj_files < <(find . -type f -name '*.csproj')

# --------------------------------------------------------------------
#  5) Build the XML contents once (it’s identical for every file)
# --------------------------------------------------------------------
read -r -d '' new_user_file <<'EOF'
<?xml version="1.0" encoding="utf-8"?>
<Project ToolsVersion="Current" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <PropertyGroup>
    <BeatSaberDir>{BEATSABER_DIR}</BeatSaberDir>
    <ProjectView>ProjectFiles</ProjectView>
  </PropertyGroup>
</Project>
EOF

# Replace the placeholder with the chosen directory.
new_user_file=${new_user_file//\{BEATSABER_DIR\}/$selected_dir}

# --------------------------------------------------------------------
#  6) Write a .user file for every csproj
# --------------------------------------------------------------------
for file in "${csproj_files[@]}"; do
  user_file="${file}.user"
  printf "%s\n" "$new_user_file" > "$user_file"
  echo "Created $user_file"
done

echo "Done."

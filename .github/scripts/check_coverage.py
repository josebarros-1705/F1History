"""Fails (exit 1) if branch coverage in a Cobertura report is below a threshold."""

import sys
import xml.etree.ElementTree as ET

path, threshold = sys.argv[1], float(sys.argv[2])
root = ET.parse(path).getroot()
branch_rate = float(root.attrib["branch-rate"]) * 100

print(f"Branch coverage: {branch_rate:.2f}% (threshold: {threshold}%)")
if branch_rate < threshold:
    print(f"FAIL: branch coverage {branch_rate:.2f}% is below the {threshold}% threshold")
    sys.exit(1)
print("PASS")

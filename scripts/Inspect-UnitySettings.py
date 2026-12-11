"""Read selected build metadata only; never save assets or dump sensitive settings."""
import argparse
import json
from pathlib import Path

import UnityPy

parser = argparse.ArgumentParser()
parser.add_argument("game_dir", type=Path)
args = parser.parse_args()
env = UnityPy.load(str(args.game_dir / "Supermarket Simulator_Data/globalgamemanagers"))
for obj in env.objects:
    if obj.type.name == "PlayerSettings":
        # UnityPy 1.25.4's Unity 6000.3.6 schema leaves four trailing bytes.
        # Selected early fields are also checked against raw strings; no write occurs.
        tree = obj.read_typetree(check_read=False)
        print(json.dumps({
            "object": "PlayerSettings", "path_id": obj.path_id,
            "companyName": tree["companyName"], "productName": tree["productName"],
            "bundleVersion": tree["bundleVersion"],
            "activeInputHandler": tree["activeInputHandler"],
            "parser": UnityPy.__version__, "strict_parse": False,
        }, ensure_ascii=False))

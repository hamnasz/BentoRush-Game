"""Generate editable BVH motion source files for the chibi chef and shared rig.

These sources cover the same named motion states as the Unity AnimationAssets
editor generator. Distances are in decimetres, and the rig faces +Z.
"""
from pathlib import Path
import math

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/"ArtSource"/"Animations"
OUT.mkdir(parents=True,exist_ok=True)
HIERARCHY="""HIERARCHY
ROOT Hips
{
  OFFSET 0 5.3 0
  CHANNELS 6 Xposition Yposition Zposition Zrotation Xrotation Yrotation
  JOINT Body
  {
    OFFSET 0 2.8 0
    CHANNELS 3 Zrotation Xrotation Yrotation
    JOINT Head
    {
      OFFSET 0 5.3 0
      CHANNELS 3 Zrotation Xrotation Yrotation
      End Site { OFFSET 0 4 0 }
    }
    JOINT ArmL
    {
      OFFSET -3.0 1.7 0
      CHANNELS 3 Zrotation Xrotation Yrotation
      End Site { OFFSET 0 -4 0 }
    }
    JOINT ArmR
    {
      OFFSET 3.0 1.7 0
      CHANNELS 3 Zrotation Xrotation Yrotation
      End Site { OFFSET 0 -4 0 }
    }
  }
  JOINT LegL
  {
    OFFSET -1.7 0 0
    CHANNELS 3 Zrotation Xrotation Yrotation
    JOINT FootL
    {
      OFFSET 0 -4.1 0
      CHANNELS 3 Zrotation Xrotation Yrotation
      End Site { OFFSET 0 -0.7 1.8 }
    }
  }
  JOINT LegR
  {
    OFFSET 1.7 0 0
    CHANNELS 3 Zrotation Xrotation Yrotation
    JOINT FootR
    {
      OFFSET 0 -4.1 0
      CHANNELS 3 Zrotation Xrotation Yrotation
      End Site { OFFSET 0 -0.7 1.8 }
    }
  }
}
"""
MOTIONS={"Idle":1.6,"Walk":.71,"Run":.49,"Carry":.76,"Pickup":.36,
         "Serve":.46,"Clean":1.15,"Celebrate":.96,"Sit":1.25}

def pose(name,t):
    p=t*math.tau
    bob=roll=head=left=right=legl=legr=footl=footr=0.
    if name=="Idle":
        bob=.12*math.sin(p);left=3*math.sin(p);right=-left;roll=1.5*math.sin(p)
    elif name in ("Walk","Run","Carry"):
        vigor=1.35 if name=="Run" else 1.
        bob=.48*abs(math.sin(p))*vigor
        legl=27*math.sin(p)*vigor;legr=-legl
        footl=-legl*.35;footr=-legr*.35
        roll=3*math.sin(p)
        left=29*math.sin(p)*vigor;right=-left
        if name=="Carry":left=right=-68;bob*=.55
    elif name=="Pickup":
        bob=-.75*math.sin(t*math.pi);left=right=-67-27*math.sin(t*math.pi);head=9
    elif name=="Serve":
        left=-67-36*math.sin(t*math.pi);right=-67-26*math.sin(t*math.pi);head=-4
    elif name=="Clean":
        bob=-.35;left=-78+25*math.sin(p*2);right=-78-25*math.sin(p*2);head=13
    elif name=="Celebrate":
        bob=1.2*abs(math.sin(p));left=right=-150*math.sin(t*math.pi);roll=7*math.sin(p)
    elif name=="Sit":
        bob=-2.3;left=-63+14*math.sin(p);right=-52-9*math.sin(p)
        legl=legr=-70;footl=footr=45;head=7
    values=[0,bob,0,0,0,0, 0,0,0, roll,head,0,
            -13,left,0,13,right,0, 0,legl,0,0,footl,0,0,legr,0,0,footr,0]
    return " ".join(f"{x:.5f}" for x in values)

for name,duration in MOTIONS.items():
    count=max(2,round(duration*30)+1)
    text=HIERARCHY+f"MOTION\nFrames: {count}\nFrame Time: 0.033333333\n"
    text+="\n".join(pose(name,i/(count-1)) for i in range(count))+"\n"
    (OUT/(name+".bvh")).write_text(text,encoding="ascii")
print(f"Generated {len(MOTIONS)} editable BVH animation source files.")

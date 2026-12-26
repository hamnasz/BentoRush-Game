"""Write editable palette materials, Input System actions, and stable Unity metadata."""
from pathlib import Path
import json
import re
import uuid
import math

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
RES = ASSETS / "Resources" / "SakuraSlice"
MATS = RES / "Materials"
MATS.mkdir(parents=True, exist_ok=True)
NAMESPACE = uuid.UUID("43b099c1-c547-4608-9d1d-faf711193d12")


def guid(name):
    return uuid.uuid5(NAMESPACE, name).hex


def action_guid(name):
    return str(uuid.uuid5(NAMESPACE, "input/" + name))


palette = (ASSETS / "SakuraSlice" / "Scripts" / "Visuals" / "ArtPalette.cs").read_text(encoding="utf-8")
colors = dict(re.findall(r'\{\s*"([A-Za-z0-9]+)"\s*,\s*"(#[A-Fa-f0-9]{6})"\s*\}', palette))
for name, color in colors.items():
    rgb = [int(color[i:i+2],16)/255 for i in (1,3,5)]
    emission = .75 if name == "Glowing" else .5 if name == "LightGlow" else 0
    material = MATS / (name + ".mat")
    if material.exists():
        continue
    material.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Shader: {{fileID: 4800000, guid: 7bd7fb9439b54f5c93716f8597dd3572, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs: []
    m_Ints: []
    m_Floats:
    - _Emission: {emission}
    - _Softness: 0.36
    - _Rim: 0.16
    m_Colors:
    - _BaseColor: {{r: {rgb[0]:.6f}, g: {rgb[1]:.6f}, b: {rgb[2]:.6f}, a: 1}}
  m_BuildTextureStacks: []
""", encoding="utf-8")

control_path = RES / "Controls.inputactions"
if not control_path.exists():
    actions = []
    for name, typ, expected in (("Move","Value","Vector2"),("Run","Button","Button"),("Pause","Button","Button")):
        actions.append({"name":name,"type":typ,"id":action_guid(name),
                        "expectedControlType":expected,"processors":"","interactions":"","initialStateCheck":typ=="Value"})
    bindings = []
    def bind(action,path,name="",composite=False,part=False):
        bindings.append({"name":name,"id":action_guid(action+"/"+str(len(bindings))),"path":path,
                         "interactions":"","processors":"","groups":"","action":action,
                         "isComposite":composite,"isPartOfComposite":part})
    for name, keys in (("WASD",("w","s","a","d")),("Arrows",("upArrow","downArrow","leftArrow","rightArrow"))):
        bind("Move","2DVector",name,True,False)
        for direction,key in zip(("up","down","left","right"),keys):
            bind("Move","<Keyboard>/"+key,direction,False,True)
    bind("Move","<Gamepad>/leftStick")
    for path in ("<Keyboard>/leftShift","<Keyboard>/rightShift","<Gamepad>/leftShoulder"):
        bind("Run",path)
    for path in ("<Keyboard>/escape","<Gamepad>/start"):
        bind("Pause",path)
    control_path.write_text(json.dumps({"name":"Sakura Controls","maps":[{"name":"Gameplay","id":action_guid("Gameplay"),
                    "actions":actions,"bindings":bindings}],"controlSchemes":[]},indent=2),encoding="utf-8")


def meta_for(p):
    relative=p.relative_to(ROOT).as_posix()
    header=f"fileFormatVersion: 2\nguid: {guid(relative)}\n"
    footer="  userData:\n  assetBundleName:\n  assetBundleVariant:\n"
    if p.is_dir():
        return header+"folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"+footer
    suffix=p.suffix.lower()
    if suffix==".cs":
        return header+"MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n"+footer
    if suffix==".asmdef":
        return header+"AssemblyDefinitionImporter:\n  externalObjects: {}\n"+footer
    if suffix==".mat":
        return header+"NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n"+footer
    if suffix==".shader":
        return header+"ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n"+footer
    if suffix==".obj":
        return header+"""ModelImporter:
  serializedVersion: 22200
  internalIDToNameTable: []
  externalObjects: {}
  materials:
    materialImportMode: 0
  animations:
    importAnimation: 0
  meshes:
    globalScale: 1
    meshCompression: 0
    addColliders: 0
    useFileScale: 0
    isReadable: 1
    weldVertices: 1
    generateSecondaryUV: 0
  tangentSpace:
    normalSmoothAngle: 60
    normalImportMode: 0
    tangentImportMode: 3
"""+footer
    if suffix==".png":
        return header+"""TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  textureType: 0
  textureShape: 1
  alphaSource: 1
  alphaIsTransparency: 1
  maxTextureSize: 256
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
"""+footer
    if suffix==".wav":
        return header+"""AudioImporter:
  externalObjects: {}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 32000
    compressionFormat: 1
    quality: 0.7
    conversionMode: 0
  forceToMono: 0
  normalize: 1
  preloadAudioData: 1
  loadInBackground: 0
"""+footer
    # Extension-specific importers fill in their defaults on first import.
    return header


assets=[p for p in ASSETS.rglob("*") if p.suffix.lower()!=".meta" and not p.name.startswith(".")]
for p in assets:
    metadata=Path(str(p)+".meta")
    if not metadata.exists():
        metadata.write_text(meta_for(p),encoding="utf-8")

print(f"{len(colors)} editable palette materials, {len(bindings) if 'bindings' in locals() else 'existing'} input bindings, {len(assets)} Unity asset metadata entries.")

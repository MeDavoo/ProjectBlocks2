SpriteFX — 34 Pixel-Art VFX Pack (Unity URP 2D)
==================================================

What's Included
---------------
- Assets/SpriteFX/Prefabs/        34 self-contained VFX prefabs (plug & play)
- Assets/SpriteFX/Assets/         34 SpriteFxAsset ScriptableObjects (timings, tags, anchors, events)
- Assets/SpriteFX/Animations/     34 AnimatorControllers + AnimationClips
- Assets/SpriteFX/Textures/       34 sprite sheets (Base, optional _add / _emissive strips + .json metadata)
- Assets/SpriteFX/Materials/      SpriteFX_Unlit, SpriteFX_Additive, SpriteFX_EmissiveGlow
- Assets/SpriteFX/Shaders/        SpriteFX/SpriteAdditive (URP 2D HDR glow shader)
- Assets/SpriteFX/Runtime/        SpriteFxPlayer.cs, SpriteFxAsset.cs, SpriteFxShowcaseController.cs
- Assets/SpriteFX/UI/             9-slice pixel-art UI frames & icons used by the Showcase scene
- Assets/Settings/                SpriteFX_VolumeProfile.asset (URP HDR Bloom profile)
- Assets/Scenes/                  SpriteFX_Showcase.unity (interactive showcase of all 34 effects)

Requirements
------------
- Unity 6 (tested on 6000.7.0f1) with Universal Render Pipeline (URP 2D Renderer).
- TextMeshPro (UGUI) for the Showcase UI scene (core TMP LiberationSans asset included).

Quick Start (Using Prefabs in Your Game)
----------------------------------------
1. Drag any prefab from `Assets/SpriteFX/Prefabs/` into your scene, or spawn via code:
       Instantiate(vfxPrefab, worldPosition, Quaternion.identity);
2. Every prefab plays automatically on Start/Enable:
   - 25 prefabs (19 one-shots and 6 sectioned spells: `black_hole`, `demon_circle`,
     `demon_skull`, `laser_beam`, `portal`, `summon`) play once cleanly and
     auto-destroy on completion (`onComplete = DestroyGameObject`).
   - 9 looping prefabs (`blizzard`, `campfire`, `fire_tornado`, `fountain`,
     `petal_gust`, `rocket_thruster`, `smoke_plume`, `staff_charge`, `will_o_wisp`)
     loop seamlessly until stopped.
3. For sectioned spells (`black_hole`, `demon_circle`, `demon_skull`, `laser_beam`,
   `portal`, `summon`, `will_o_wisp`), call `player.TriggerEnd()` to smoothly
   transition from the loop section into the end animation.

Enabling HDR Bloom & Glow
-------------------------
1. In your URP Asset (`UniversalRenderPipelineAsset`), enable **HDR**.
2. On your Camera (`UniversalAdditionalCameraData`), enable **Post Processing**.
3. Add a **Global Volume** and assign `Assets/Settings/SpriteFX_VolumeProfile.asset`
   (or copy its `Bloom` override into your scene's Volume Profile).

Interactive Showcase Scene
--------------------------
Open `Assets/Scenes/SpriteFX_Showcase.unity` and press Play:
- Sidebar / A, D / Arrow Keys : Switch VFX
- Space                        : Replay effect
- E                            : Trigger `end` phase on sectioned effects
- G                            : Toggle Focus View / All-34 Grid View
- B                            : Cycle Dark / Mid / Light background
- L                            : Toggle Bloom & Emissive overlay
- H                            : Hide/Show UI (clean recording mode)

License
-------
MIT License (Copyright (c) 2026 Long Nguyen) — free for personal & commercial projects.

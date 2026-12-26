"""Which recording becomes which game sound. Read by master.py; sources and licences: Assets/_Project/Audio/QUELLEN.md.

from: recordings (wildcards allowed), {f, cut, pitch, pick} for a part of one, or a list of layers for a composed sound.
split: a recording holds several hits. n: number of variants. max: longest length in seconds. pitch: semitones.
"""
W, I, F, L, U, M, A = "Sfx/Weapons", "Sfx/Impacts", "Sfx/Footsteps", "Sfx/Foley", "Sfx/UI", "Music", "Ambience"


def cuts(f, *spans, **more):
    return [dict(f=f, cut=list(s), **more) for s in spans]


SOUNDS = {
    # ---- weapons besides the shots
    "explosion": dict(to=W, n=3, max=3.2, low=30, **{"from": ["explosions-4/explosion1_0", "Chunky_Explosion", "battle-at-sea/cannon_hit_1.ogg"]}),
    "explosion_far": dict(to=W, n=3, max=3.5, gain=-8, low=30, slow=True, **{"from": ["Muffled_Distant_Explosion", "explosion_somewhere_far", {"f": "Chunky_Explosion", "pitch": -3}]}, lp=500),
    "reload_mag_out": dict(to=W, n=3, gain=-10, max=0.4, split=True, gap=0.08, **{"from": cuts("assaultriflereload1", (0, 0.55)) + cuts("gunreload1", (0, 0.55)) + cuts("gun_reload.2", (0, 0.5))}),
    "reload_mag_in": dict(to=W, n=3, gain=-9, max=0.4, split=True, gap=0.08, **{"from": cuts("assaultriflereload1", (0.5, 1.1)) + cuts("gunreload1", (0.5, 1.1)) + cuts("gun_reload.2", (0.4, 0.95))}),
    "reload_slide": dict(to=W, n=3, gain=-9, max=0.6, **{"from": ["gun_reload.1", "shotguncock", {"f": "gun_reload.1", "pitch": 1.5}]}),
    "reload_bolt": dict(to=W, n=3, gain=-9, max=0.7, pitch=-2, **{"from": ["shotguncock", "gun_reload.1", "mechanical2"]}),
    "reload_shell": dict(to=W, n=4, gain=-11, max=0.3, split=True, gap=0.12, snap=14, lp=4500, **{"from": ["Subsequent Shells", "First Shell", "Shell in Chamber"]}),
    "reload_pump": dict(to=W, n=2, gain=-9, max=0.6, **{"from": ["shotguncock", {"f": "shotguncock", "pitch": -2}]}),
    "reload_cell_out": dict(to=W, n=2, gain=-11, max=0.6, **{"from": [[dict(f="metalLatch"), dict(f="steam hisses - Marker #1", at=0.05, db=-12, lp=6000, cut=[0, 0.5], out=0.35)], [dict(f="UnlockDoor.wav"), dict(f="steam hisses - Marker #3", at=0.08, db=-13, lp=6000, cut=[0, 0.5], out=0.35)]]}),
    "reload_cell_in": dict(to=W, n=2, gain=-10, max=0.9, **{"from": [[dict(f="metal_button_press1"), dict(f="powerup.wav", at=0.08, db=-10, lp=2500, cut=[0, 0.8], out=0.4)], [dict(f="metal_button_press2"), dict(f="powerup.wav", at=0.1, db=-10, pitch=-3, lp=2200, cut=[0, 0.7], out=0.4)]]}),
    "dry_fire": dict(to=W, n=3, gain=-12, max=0.15, snap=12, **{"from": ["metalClick", "sfx100v2_switch_01", "lock_03"]}),
    "weapon_swap": dict(to=W, n=3, gain=-11, max=0.6, **{"from": [[dict(f="cloth1"), dict(f="metalLatch", at=0.18, db=-9)], [dict(f="handleSmallLeather.ogg"), dict(f="metal_interaction2", at=0.12, db=-8)], [dict(f="cloth2"), dict(f="lightclunk1", at=0.15, db=-7)]]}),
    "grenade_pin": dict(to=W, n=2, gain=-11, max=0.6, **{"from": ["workshop - clink2", "workshop - clink3"]}),
    "grenade_throw": dict(to=W, n=3, gain=-12, max=0.4, airy=True, **{"from": ["swishes/*swish-7.wav", "swishes/*swish-9.wav", "swishes/*swish-4.wav"]}, pitch=-3),
    "casing_concrete": dict(to=W, n=4, gain=-18, max=0.6, bright=True, **{"from": ["workshop - ping.wav", "pings and scrapes - Marker #25", "pings and scrapes - Marker #26", "workshop - dull ping.wav"]}),
    "casing_dirt": dict(to=W, n=3, gain=-19, max=0.2, lp=3500, **{"from": ["clink1_0", "clink2.wav", "clink3.wav"]}),
    "casing_grass": dict(to=W, n=3, gain=-21, max=0.16, lp=2500, **{"from": ["clink2.wav", "clink3.wav", "clink1_0"]}),

    # ---- impacts
    "impact_flesh": dict(to=I, n=4, max=0.35, lp=3200, **{"from": ["qubodupImpactMeat01.flac", "qubodupImpactMeat02.flac", "wood_hit_07", "thud3"]}),
    "impact_concrete": dict(to=I, n=5, max=0.6, **{"from": ["qubodupImpactStone.flac", "bfh1_rock_hit_01", "bfh1_rock_falling_02", "item_stone_01", "bfh1_rock_breaking_03"]}),
    "impact_metal": dict(to=I, n=5, max=0.7, gain=-3, shrill=-7, **{"from": ["qubodupImpactMetal.flac", "bfh1_metal_hit_02", "bfh1_metal_hit_04", "bfh1_metal_hit_05", "metal_hit_01"]}),
    "impact_wood": dict(to=I, n=5, max=0.45, **{"from": ["qubodupImpactWood.flac", "bfh1_wood_hit_02", "bfh1_wood_hit_03", "wood_hit_03", "sfx100v2_wood_hit_01"]}),
    "impact_dirt": dict(to=I, n=4, max=0.4, gain=-3, lp=3000, **{"from": ["bfh1_rock_falling_02", "bfh1_hit_02", "stones_01", "bfh1_hit_07"]}),
    "impact_grass": dict(to=I, n=4, max=0.35, gain=-6, lp=3800, **{"from": ["rustle10", "rustle09", "rustle05", "rustle02"]}, airy=True),
    "impact_glass": dict(to=I, n=4, max=0.9, gain=-5, shrill=-6, **{"from": ["bfh1_glass_breaking_0[1346]"]}),
    # one swish passes and drops in pitch, a thin breath of steam underneath gives it air
    "bullet_whiz": dict(to=I, n=4, max=0.55, gain=-8, airy=True, slow=True, shrill=-8, **{"from": [[dict(f="swishes/*swish-%d.wav" % a, pitch=p), dict(f="swishes/*swish-%d.wav" % b, pitch=p - 5, at=0.07, db=-2), dict(f="swishes/*swish-%d.wav" % a, pitch=p - 9, at=0.16, db=-7), dict(f="steam hisses - Marker #2", cut=[0.1, 0.5], hp=700, lp=3800, db=-13, **{"in": 0.12, "out": 0.24})] for a, b, p in ((3, 9, 1), (8, 7, 0), (9, 4, 2), (6, 8, -1))]}),

    # ---- footsteps
    "step_grass_walk": dict(to=F, n=6, max=0.4, gain=-4, lp=5000, airy=True, **{"from": ["leaves01", "leaves02", "rustle10", "rustle09", "rustle17", "rustle05"]}, pitch=-3),
    "step_grass_run": dict(to=F, n=6, max=0.34, gain=-1, lp=5500, airy=True, **{"from": ["rustle10", "leaves01", "rustle09", "rustle12", "leaves02", "rustle02"]}, pitch=-2),
    "step_dirt_walk": dict(to=F, n=6, max=0.32, gain=-3, lp=3200, **{"from": ["RPGsounds*footstep0[0-5]"]}, pitch=-1),
    "step_dirt_run": dict(to=F, n=6, max=0.28, lp=3600, **{"from": ["RPGsounds*footstep0[2-7]"]}),
    "step_gravel_walk": dict(to=F, n=6, max=0.6, gain=-4, **{"from": ["gravel_and_ice_0[2-7]"]}, pitch=-1),
    "step_gravel_run": dict(to=F, n=6, max=0.45, gain=-1, **{"from": ["gravel_and_ice_08", "gravel_and_ice_09", "gravel_and_ice_1[0-4]"]}),
    "step_concrete_walk": dict(to=F, n=6, max=0.35, gain=-3, **{"from": ["Fantozzi-Stone*.flac"]}, lp=4500, pitch=-1),
    "step_concrete_run": dict(to=F, n=6, max=0.3, **{"from": ["Fantozzi-Stone*.flac"]}, lp=5500),
    "step_wood_walk": dict(to=F, n=6, max=0.35, gain=-3, **{"from": ["wood_hit_09", "wood_hit_07", "wood_misc_06", "wood_misc_08", "wood_hit_05", "wood_misc_07"]}, lp=2600, pitch=-1),
    "step_wood_run": dict(to=F, n=6, max=0.3, **{"from": ["wood_hit_09", "wood_hit_07", "wood_misc_06", "wood_misc_08", "wood_hit_05", "wood_misc_07"]}, lp=3400, pitch=0.6),
    "step_metal_walk": dict(to=F, n=6, max=0.4, gain=-5, shrill=-8, **{"from": ["100-CC0-SFX_0/*metal_08", "metal_10", "metal_01", "metal_07", "metal_03", "metal_09"]}, lp=3500),
    "step_metal_run": dict(to=F, n=6, max=0.35, gain=-2, shrill=-8, **{"from": ["metal_10", "100-CC0-SFX_0/*metal_08", "metal_07", "metal_01", "metal_09", "metal_03"]}, lp=4200, pitch=1),
    "step_sand_walk": dict(to=F, n=6, max=0.4, gain=-4, **{"from": ["Fantozzi-Sand*.flac"]}, lp=4500, pitch=-1),
    "step_sand_run": dict(to=F, n=6, max=0.34, gain=-1, **{"from": ["Fantozzi-Sand*.flac"]}, lp=5500),
    "step_snow_walk": dict(to=F, n=6, max=0.6, gain=-4, **{"from": ["Snow_Shoes-0[1-6]"]}, pitch=-1),
    "step_snow_run": dict(to=F, n=6, max=0.45, gain=-1, **{"from": ["Snow_Shoes-1[0-5]"]}),

    # ---- foley
    "player_hurt": dict(to=L, n=4, max=0.5, gain=-3, lp=3500, **{"from": [[dict(f="thud3"), dict(f="grunt_05", at=0.03, db=-6)], [dict(f="qubodupImpactMeat01.flac", lp=2500), dict(f="hurt_05", at=0.03, db=-6)], [dict(f="thud2"), dict(f="hurt_03", at=0.03, db=-6)], [dict(f="qubodupImpactMeat02.flac", lp=2500), dict(f="grunt_04", at=0.03, db=-6)]]}),
    "body_fall": dict(to=L, n=3, max=0.8, gain=-2, lp=2500, **{"from": [[dict(f="thud2"), dict(f="dropLeather", at=0.1, db=-3), dict(f="cloth1", db=-8)], [dict(f="bfh1_hit_02"), dict(f="cloth2", at=0.02, db=-4), dict(f="thud3", at=0.16, db=-6)], [dict(f="dropLeather"), dict(f="wood_hit_07", at=0.08, db=-4), dict(f="cloth3", at=0.05, db=-6)]]}),
    "dodge_roll": dict(to=L, n=3, max=0.6, gain=-8, lp=3500, airy=True, **{"from": [[dict(f="cloth1"), dict(f="thud3", at=0.2, db=-9)], [dict(f="cloth4"), dict(f="dropLeather", at=0.18, db=-8)], [dict(f="cloth2"), dict(f="thud2", at=0.2, db=-10)]]}),
    "heartbeat": dict(to=L, n=1, max=1.0, gain=-3, low=28, slow=True, **{"from": cuts("heartbeat.mp3_.flac", (0, 1.4))}),
    "crate_open": dict(to=L, n=3, max=0.9, gain=-6, **{"from": [[dict(f="metalLatch"), dict(f="doorOpen_1", at=0.08, db=-3)], [dict(f="UnlockDoor.wav"), dict(f="wood_misc_04", at=0.22, db=-2)], [dict(f="metalClick"), dict(f="creak3", at=0.12, db=-6), dict(f="wood_close_01", at=0.3, db=-4)]]}),
    "loot_rummage": dict(to=L, n=4, max=1.0, gain=-9, airy=True, shrill=-7, **{"from": [[dict(f="clothBelt.ogg"), dict(f="handleSmallLeather2", at=0.3, db=-3)], [dict(f="cloth1"), dict(f="metal_02", at=0.2, db=-12), dict(f="cloth4", at=0.4, db=-2)], [dict(f="handleSmallLeather.ogg"), dict(f="beltHandle2", at=0.25, db=-7), dict(f="cloth2", at=0.4)], [dict(f="cloth3"), dict(f="item_wood_01", at=0.25, db=-9), dict(f="clothBelt.ogg", at=0.35, db=-3)]]}),
    # the big moment of a crate in the hub
    "crate_reveal": dict(to=L, n=2, max=1.6, gain=-9, slow=True, airy=True, **{"from": [[dict(f="musicbox4_happy_polka", cut=[49.26, 50.9], hp=400, lp=6000, pitch=p, **{"in": 0.004, "out": 0.9}), dict(f="handleCoins.ogg", at=0.05, db=-14, lp=5000)] for p in (0, 2)]}),
    # heard once for every item that turns up: a short light handful of stuff, nothing that rings
    "loot_reveal": dict(to=L, n=4, max=0.24, gain=-17, air=0.05, shrill=-10, lp=3200, **{"from": [[dict(f="handleSmallLeather2", cut=[0, 0.2], out=0.1), dict(f="metal_02", at=0.05, db=-13, cut=[0, 0.14], out=0.09)], [dict(f="cloth1", cut=[0, 0.2], out=0.1), dict(f="beltHandle2", at=0.04, db=-9, cut=[0, 0.16], out=0.1)], [dict(f="handleSmallLeather.ogg", cut=[0, 0.2], out=0.1), dict(f="item_wood_01", at=0.05, db=-12, cut=[0, 0.14], out=0.09)], [dict(f="cloth3", cut=[0, 0.2], out=0.1), dict(f="handleCoins.ogg", at=0.04, db=-15, cut=[0, 0.16], out=0.1)]]}),
    "kill_streak": dict(to=L, n=2, max=1.5, gain=-7, **{"from": [[dict(f="bell_ding4", pitch=-3), dict(f="bell_ding4", at=0.12, pitch=2, db=-2)], [dict(f="bell_ding3", pitch=-5), dict(f="bell_ding3", at=0.12, db=-2)]]}),
    # every tap: a small round pop with a crisp edge
    "ui_tap": dict(to=U, n=3, max=0.12, gain=2, **{"from": [[dict(f="kenney_interfaceSounds/drop_00%d" % k), dict(f="kenney_interfaceSounds/click_003", db=-14)] for k in (2, 3, 4)]}, lp=5000),
    # something good turns up while searching: one soft bell for blue, two for purple, three for gold. Quiet on purpose
    "loot_rare": dict(to=U, n=2, max=0.7, gain=-3, slow=True, airy=True, air=0.08, lp=4500, **{"from": [[dict(f="bell_ding4", pitch=p, cut=[0.02, 1.2], out=0.4)] for p in (12, 12.4)]}),
    "loot_epic": dict(to=U, n=2, max=0.95, gain=-1, slow=True, airy=True, air=0.08, lp=4500, **{"from": [[dict(f="bell_ding4", pitch=p, cut=[0.02, 1.2], out=0.4, db=-2), dict(f="bell_ding4", pitch=p + 4, at=0.09, cut=[0.02, 1.2], out=0.4)] for p in (12, 12.4)]}),
    "loot_legendary": dict(to=U, n=2, max=1.3, gain=1, slow=True, airy=True, air=0.1, lp=5000, **{"from": [[dict(f="bell_ding4", pitch=p, cut=[0.02, 1.2], out=0.4, db=-3), dict(f="bell_ding4", pitch=p + 4, at=0.09, cut=[0.02, 1.2], out=0.4, db=-1.5), dict(f="bell_ding4", pitch=p + 7, at=0.18, cut=[0.02, 1.2], out=0.4)] for p in (12, 12.4)]}),

    # ---- Industrial Zone and Harvest Fields
    "shift_siren": dict(to=L, n=1, max=6.4, slow=True, gain=-4, **{"from": [[dict(f="siren_0", cut=[26.1, 32.0], pitch=-2, **{"in": 0.7, "out": 1.5})]]}, lp=2600, airy=True),
    "storm_siren": dict(to=L, n=1, max=6.4, slow=True, gain=-4, **{"from": [[dict(f="siren_0", cut=[21.5, 26.1], pitch=-5, **{"in": 0.8, "out": 1.5})]]}, lp=1800, airy=True),
    "train_horn": dict(to=L, n=2, max=3.5, slow=True, gain=-4, airy=True, lp=2200, **{"from": [[dict(f="theircoming3_0", cut=[0, 1.1], out=0.35), dict(f="theircoming3_0", cut=[0, 2.4], at=0.85, out=0.7)], [dict(f="theircoming3_0", cut=[0, 1.6], out=0.4, pitch=-2)]]}),
    "train_brake": dict(to=L, n=1, max=5, slow=True, gain=-7, shrill=-9, airy=True, **{"from": [[dict(f="workshop - scrapes", cut=[0, 5], pitch=-7, lp=2600, **{"in": 0.4, "out": 1.5}), dict(f="rocket_engine.001", cut=[0.5, 5.5], db=-4, **{"in": 0.3, "out": 2})]]}),
    "press_horn": dict(to=L, n=1, max=1.2, gain=-4, slow=True, airy=True, lp=2400, **{"from": cuts("theircoming3_0", (0, 1.0), pitch=3)}),
    "press_slam": dict(to=L, n=2, max=2.2, low=30, **{"from": [[dict(f="clang - Marker #10.wav"), dict(f="bang_03", db=-2), dict(f="bfh1_metal_falling_01", at=0.12, db=-9)], [dict(f="clang - Marker #11.wav"), dict(f="bang_10", db=-3, lp=1500), dict(f="workshop - loud clatter", at=0.15, db=-12)]]}),
    "press_lever": dict(to=L, n=1, max=0.6, gain=-6, **{"from": ["mechanical-sounds/clank1"]}, pitch=-2),
    "furnace_bell": dict(to=L, n=1, max=4.5, gain=-6, shrill=-8, **{"from": [[dict(f="clang - Marker #3.wav", at=[0, 0.85, 1.7], cut=[0, 2.6], out=1.2)]]}),
    "slag_flow": dict(to=L, n=1, loop=True, cross=0.6, gain=-8, **{"from": ["water_boiling"]}, pitch=-9),
    "steam_hiss": dict(to=L, n=2, max=1.8, gain=-10, airy=True, bright=True, slow=True, **{"from": ["steam hisses - Marker #1", "steam hisses - Marker #3"]}, lp=5000, pitch=-3),
    "steam_burst": dict(to=L, n=3, max=1.2, gain=-5, airy=True, **{"from": [[dict(f="steam hisses - Marker #%d" % k, lp=4500, cut=[0, 1.2], out=0.9), dict(f="bang_0%d" % b, db=-9, lp=700)] for k, b in ((1, 3), (2, 7), (4, 8))]}),
    "gas_leak": dict(to=L, n=1, loop=True, cross=0.5, gain=-12, bright=True, **{"from": ["Compressed Gas Leak"]}, pitch=-7),
    "electric_crackle": dict(to=L, n=2, max=1.4, gain=-9, airy=True, shrill=-8, snap=8, **{"from": cuts("snaploop", (0.2, 1.7), (2.2, 3.8))}, lp=4500),
    "electric_zap": dict(to=L, n=3, max=0.9, gain=-6, airy=True, shrill=-8, **{"from": ["electricity-game-sound-pack/hit.wav", "electricity-game-sound-pack/groundhit", "buzz_0"]}, lp=6000),
    "power_down": dict(to=L, n=1, max=2.6, gain=-5, slow=True, airy=True, **{"from": ["MachinePowerOff"]}, lp=3500, pitch=-3),
    "power_up": dict(to=L, n=1, max=2.6, gain=-6, slow=True, airy=True, **{"from": [[dict(f="switch on.wav"), dict(f="loop_generator_1", at=0.25, db=-4, lp=900, **{"in": 1.2, "out": 0.9}, cut=[0, 2.4])]]}),
    "vault_door": dict(to=L, n=1, max=4, gain=-2, slow=True, low=30, airy=True, **{"from": [[dict(f="old_elevator_door", pitch=-6, lp=2200), dict(f="clang - Marker #9.wav", at=2.6, db=-6, cut=[0, 1.6], out=1.0)]]}),
    "crane_groan": dict(to=L, n=2, max=3, snap=22, gain=-6, slow=True, shrill=-8, airy=True, **{"from": cuts("creaky_door_hinge", (0, 2.1), (0.4, 2.3))}, lp=1800, pitch=-10),
    "crate_drop": dict(to=L, n=2, max=1.6, gain=-1, **{"from": [[dict(f="bang_10", lp=900), dict(f="workshop - metal clatter", db=-7)], [dict(f="bang_03", lp=900), dict(f="bfh1_metal_falling_02", db=-6), dict(f="workshop - clatter", at=0.12, db=-14)]]}),
    "metal_drip": dict(to=L, n=3, max=0.6, gain=-14, **{"from": ["workshop - ping2", "plop_01", "plop_02"]}, lp=3500),
    "field_fire": dict(to=L, n=2, max=5, gain=-8, slow=True, airy=True, **{"from": cuts("fireplace-sound-loop/fire", (1, 6.5), (12, 17.5))}, lp=5000, pitch=-2),
    "storm_gust": dict(to=L, n=3, max=4, gain=-6, slow=True, airy=True, **{"from": [[dict(f="wind1/wind%d" % k, cut=[c, c + 4], **{"in": 1.0, "out": 1.6}), dict(f="noise_01", loop=4, db=-15, hp=2000, lp=5000, **{"in": 1.2, "out": 1.6})] for k, c in ((1, 5), (2, 20), (3, 40))]}),
    "combine_start": dict(to=L, n=1, max=3.5, gain=-4, slow=True, airy=True, **{"from": [[dict(f="Car_Engine_Start_Up", pitch=-7, lp=1800), dict(f="engine_sound.mp3", cut=[6, 8.5], at=1.6, db=-3, **{"in": 0.7, "out": 0.8})]]}),
    "combine_engine": dict(to=L, n=2, max=3.4, gain=-5, slow=True, airy=True, **{"from": [[dict(f="engine_sound.mp3", cut=[6, 9.2], **{"in": 0.25, "out": 0.4}), dict(f="workshop - machine", cut=[3, 6.2], db=-13, lp=2500, **{"in": 0.25, "out": 0.4})], [dict(f="engine_sound_1.mp3", cut=[9, 12.2], **{"in": 0.25, "out": 0.4}), dict(f="workshop - machine", cut=[6, 9.2], db=-13, lp=2500, **{"in": 0.25, "out": 0.4})]]}),
    "combine_stop": dict(to=L, n=1, max=2.8, gain=-5, slow=True, airy=True, **{"from": ["Car_Engine_Turning_Off"]}, pitch=-6, lp=1800),
    "plane_flyby": dict(to=L, n=1, max=6, gain=-3, slow=True, airy=True, **{"from": [[dict(f="engine_sound_1.mp3", cut=[4, 9.5], pitch=5, **{"in": 2.6, "out": 2.4})]]}, lp=2600),
    "pivot_start": dict(to=L, n=1, max=3.2, gain=-7, slow=True, airy=True, **{"from": [[dict(f="pump_01", lp=1800, **{"in": 0.8, "out": 1.0}), dict(f="creak2", at=0.5, db=-6, pitch=-6)]]}),
    "sprinkler": dict(to=L, n=2, max=1.6, gain=-13, slow=True, airy=True, **{"from": [[dict(f="steam hisses - Marker #%d" % k, lp=4500, cut=[0, 0.24], at=[0, 0.24, 0.48, 0.72, 0.96], **{"in": 0.05, "out": 0.18})] for k in (2, 4)]}),

    # ---- Depot
    "crossing_bell": dict(to=L, n=2, max=0.85, gain=-7, shrill=-7, **{"from": ["bell_ding1", "bell_ding2"]}),
    "express_pass": dict(to=L, n=2, max=4.6, low=30, slow=True, airy=True, **{"from": [[dict(f="rocket_engine.001", cut=[c / 10, c / 10 + 4.4], pitch=2, **{"in": 1.3, "out": 1.8}), dict(f="wind1/wind2", cut=[c, c + 4.4], db=-4, **{"in": 1.4, "out": 1.8}), dict(f="bfh1_metal_hit_02", lp=1500, pitch=-7, db=-8, at=[1.2, 1.32, 1.68, 1.8, 2.16, 2.28, 2.64, 2.76, 3.12, 3.24])] for c in (3, 10)]}),
    "steam_chuff": dict(to=L, n=4, max=0.42, gain=-6, airy=True, **{"from": [[dict(f="steam hisses - Marker #%d" % k, lp=1900, cut=[0.02, 0.42], **{"in": 0.015, "out": 0.3}), dict(f="bang_03", db=-9, lp=350, cut=[0, 0.4], out=0.25)] for k in (1, 2, 3, 4)]}),
    "steam_whistle": dict(to=L, n=2, max=2.5, gain=-7, slow=True, airy=True, shrill=-7, **{"from": ["steamwhistle_0", "steam_whistle.wav"]}, lp=3500, pitch=-2),
    "wagon_roll": dict(to=L, n=3, max=2.6, gain=-6, slow=True, airy=True, **{"from": [[dict(f="bowling_roll-nofadeout", cut=[c, c + 2.4], **{"in": 0.4, "out": 0.8}), dict(f="metal_10", lp=1800, pitch=-5, db=-4, at=[0.5, 0.68, 1.5, 1.68])] for c in (0.3, 0.9, 1.5)]}),
    "flap_board": dict(to=L, n=3, max=0.24, gain=-12, **{"from": [[dict(f="typewriter", at=[0, 0.05, 0.1, 0.15], lp=4500)], [dict(f="bookFlip3")], [dict(f="typewriter", pitch=-3, at=[0, 0.06, 0.12], lp=4500)]]}),
    "coupling_clank": dict(to=L, n=3, max=1.4, gain=-2, low=35, **{"from": [[dict(f="Harder Metal Hits.wav", cut=[0, 0.5], out=0.3), dict(f="clang - Marker #8.wav", db=-3, cut=[0, 1.4], out=0.9)], [dict(f="metal_slam_01", pitch=-5), dict(f="clang - Marker #6.wav", db=-3, cut=[0, 1.4], out=0.9)], [dict(f="Metal Hit 1.wav", pitch=-3), dict(f="clang - Marker #7.wav", db=-3, cut=[0, 1.4], out=0.9)]]}),
    "turntable_turn": dict(to=L, n=1, loop=True, cross=0.8, gain=-9, **{"from": ["loop_generator_1"]}, pitch=-2),
    "gate_roll": dict(to=L, n=2, max=2.4, gain=-3, slow=True, airy=True, **{"from": [[dict(f="old_elevator_door", pitch=p, lp=2400, cut=[0, 2.4], out=0.7), dict(f="bowling_roll-nofadeout", cut=[0, 2.2], db=-3, **{"in": 0.1, "out": 0.9})] for p in (-4, -6)]}),
    "ghost_arrival": dict(to=L, n=1, max=6.5, gain=-3, slow=True, airy=True, low=30, **{"from": [[dict(f="rocket_engine.001", cut=[0, 6], **{"in": 2, "out": 2.5}), dict(f="steam hisses - Marker #2", at=[1.2, 3.4], db=-12, lp=2200, out=0.9), dict(f="steamwhistle_0", at=2.4, db=-14, pitch=-7, lp=1200, **{"in": 0.5, "out": 1.2})]]}),
    "derail_crash": dict(to=L, n=1, max=3.6, low=30, **{"from": [[dict(f="ship_ram_ship_shortened", cut=[0, 3.4], out=1.4), dict(f="clang - Marker #11.wav", at=0.25, db=-3, cut=[0, 2.5], out=1.2), dict(f="workshop - loud clatter", at=0.7, db=-8), dict(f="stones_03", at=1.1, db=-9)]]}),
    "turret_shot": dict(to=L, n=2, max=2.2, low=30, **{"from": ["cannon_fire_0", {"f": "cannon_02", "pitch": -4}]}, lp=3500),
    "mail_drop": dict(to=L, n=2, max=0.7, gain=-6, lp=2200, **{"from": [[dict(f="dropLeather", pitch=-3), dict(f="thud3", db=-4)], [dict(f="cloth1", db=-4), dict(f="thud2", at=0.05)]]}),

    # ---- Blackpine Forest
    "ice_crack": dict(to=L, n=4, max=1.4, gain=-6, shrill=-6, **{"from": ["LedasLuzta.ogg", "LedasLuzta2.ogg", "LedasLuzta4.ogg", "LedasLuzta5.ogg"]}, pitch=-5, lp=5000),
    "ice_break": dict(to=L, n=2, max=1.8, gain=-1, low=35, **{"from": [[dict(f="LedasLuzta33", pitch=-7), dict(f="bang_03", db=-4, lp=700), dict(f="bfh1_rock_breaking_01", db=-5, pitch=-4)], [dict(f="LedasLuzta4", pitch=-8), dict(f="bang_10", db=-4, lp=700), dict(f="bfh1_rock_breaking_02", db=-5, pitch=-4)]]}),
    "ice_splash": dict(to=L, n=2, max=1.3, gain=-3, airy=True, **{"from": [[dict(f="splash_01", pitch=-4), dict(f="splash_05", at=0.12, db=-4)], [dict(f="splash_03", pitch=-4), dict(f="splash_08", at=0.15, db=-4)]]}, lp=5000),
    "ice_freeze": dict(to=L, n=1, max=2.0, gain=-12, airy=True, **{"from": [[dict(f="LedasLuzta2.ogg", at=[0, 0.7], pitch=2, lp=6000, db=-3), dict(f="LedasLuzta5.ogg", at=[0.3, 1.0], pitch=4, lp=6000, db=-6)]]}),
    "trap_snap": dict(to=L, n=2, max=0.8, gain=-2, **{"from": [[dict(f="metal_slam_01"), dict(f="chain_01", at=0.06, db=-14, lp=5000)], [dict(f="Hard Metal Hits.wav", cut=[0, 0.4], out=0.25), dict(f="metal_spring_02", at=0.02, db=-10), dict(f="chain_02", at=0.08, db=-14, lp=5000)]]}),
    "trap_net": dict(to=L, n=2, max=0.9, gain=-8, airy=True, slow=True, **{"from": [[dict(f="swishes/*swish-9.wav", pitch=-5), dict(f="cloth1", at=0.15, db=-3), dict(f="rustle05", at=0.2, db=-9, lp=4000)], [dict(f="swishes/*swish-7.wav", pitch=-5), dict(f="clothBelt.ogg", at=0.15, db=-4, lp=4000), dict(f="cloth2", at=0.2, db=-3)]]}),
    "trap_creak": dict(to=L, n=2, max=0.45, gain=-8, slow=True, airy=True, **{"from": cuts("tree_creak.flac", (0.2, 0.75), (2.0, 2.55))}, lp=3500),
    "trap_log": dict(to=L, n=2, max=1.1, gain=-2, low=35, **{"from": [[dict(f="swishes/*swish-9.wav", pitch=-8, db=-8), dict(f="workshop - wood clap.wav", at=0.2, pitch=-5), dict(f="wood_hit_07", at=0.2, db=-1)], [dict(f="swishes/*swish-7.wav", pitch=-8, db=-8), dict(f="workshop - wood clap 2", at=0.2, pitch=-6), dict(f="bang_03", at=0.2, db=-5, lp=600)]]}, slow=True),
    "sled_ride": dict(to=L, n=2, max=1.5, gain=-9, slow=True, airy=True, **{"from": [[dict(f="noise_02", cut=[0.2, 1.6], lp=2400, hp=300, **{"in": 0.3, "out": 0.4}), dict(f="Snow_Shoes-0%d" % k, at=[0.1, 0.6], db=-9)] for k in (3, 5)]}),
    "sled_hit": dict(to=L, n=2, max=0.8, gain=-2, **{"from": [[dict(f="thud2"), dict(f="Snow_Shoes-12", at=0.05, db=-5), dict(f="wood_hit_07", db=-2)], [dict(f="thud3"), dict(f="Snow_Shoes-14", at=0.05, db=-5), dict(f="bfh1_hit_02", db=-2)]]}),
    "gondola_bell": dict(to=L, n=1, max=3.6, gain=-8, shrill=-7, **{"from": [[dict(f="bell_ding1", at=[0, 0.6, 1.2])]]}),
    "gondola_run": dict(to=L, n=1, max=8, gain=-9, slow=True, airy=True, **{"from": [[dict(f="loop_generator_1", loop=8, lp=1100, **{"in": 1.5, "out": 2.5}), dict(f="winch - Marker #8", at=[0.6, 4.0], db=-15, lp=3000)]]}),
    "stag_call": dict(to=L, n=2, max=3.2, gain=-7, slow=True, airy=True, far=0.9, cut=1600, **{"from": cuts("hunting_horn", (0.45, 1.95), (3.5, 5.05), pitch=-5)}),
    "season_horn": dict(to=L, n=1, max=3.2, gain=-4, slow=True, airy=True, **{"from": cuts("hunting_horn", (1.98, 5.0))}),
    "whiteout_wind": dict(to=L, n=3, max=4.4, gain=-7, slow=True, airy=True, **{"from": [[dict(f="windy_ambiance_0", cut=[c, c + 4.4], pitch=2, **{"in": 1.1, "out": 1.4})] for c in (6, 25, 50)]}),
    "market_music": dict(to=L, n=1, max=5.2, gain=-9, slow=True, airy=True, **{"from": cuts("musicbox1_spooky_waltz", (0, 5.2))}, pitch=-0.4),
    "market_lights": dict(to=L, n=1, max=1.8, gain=-9, slow=True, airy=True, **{"from": [[dict(f="switch on.wav"), dict(f="loop_generator_1", at=0.1, db=-13, pitch=5, lp=1500, cut=[0, 1.5], **{"in": 0.3, "out": 0.9})]]}),
    "season_flare": dict(to=L, n=1, max=1.6, gain=-8, slow=True, airy=True, **{"from": [[dict(f="ignition.flac", lp=5000), dict(f="steam hisses - Marker #1", at=0.3, db=-9, lp=3500, cut=[0, 1.2], out=0.9)]]}),
    "wolf_howl": dict(to=L, n=3, max=5.2, gain=-5, slow=True, airy=True, denoise=30, steady=True, low=260, **{"from": cuts("wolf_howls", (3.3, 8.4), (8.6, 13.6), (20.2, 26.0))}, lp=2600),
    "wolf_growl": dict(to=L, n=3, max=0.8, gain=-4, slow=True, **{"from": ["dog-growl", "dog-grumble", "dog-snarl"]}, pitch=-3, lp=4000),
    "wolf_bite": dict(to=L, n=3, max=0.4, gain=-4, **{"from": [[dict(f="dog-snarl", cut=[c, c + 0.32], pitch=p, out=0.12), dict(f="wood_cracking_04", at=0.12, db=-9, pitch=-4)] for c, p in ((0.05, -2), (0.2, -3), (0.12, -1))]}),
    "wolf_yelp": dict(to=L, n=3, max=0.8, gain=-4, slow=True, **{"from": [[dict(f="dog_whine_118970", cut=[0.26, 0.82], pitch=-3, out=0.25)], [dict(f="dog_whine_118970", cut=[1.68, 2.12], pitch=-3, out=0.2)], [dict(f="dog_yelp_452180", cut=[0.74, 1.1], pitch=-2, out=0.2, db=-3), dict(f="dog_whine_118970", cut=[1.68, 2.1], pitch=-4, at=0.2, out=0.2)]]}, lp=4500),

    # ---- music and ambience
    "music_base": dict(to=M, n=2, loop=True, cross=1.5, gain=-3, squeeze=2, **{"from": ["post-apocalyptic_morning_bpm80_0", "spagetti_western"]}),
    "music_explore": dict(to=M, n=2, loop=True, cross=1.5, gain=-5, squeeze=4, **{"from": ["post-apocalyptic_afternoon_bpm85_0", "emptycity-background-music/EmptyCity"]}),
    "music_night": dict(to=M, n=2, loop=True, cross=4, gain=-6, squeeze=4, **{"from": ["post-apocalyptic_night_bpm80_0", {"f": "horror-atmosphere/Juhani", "cut": [20, 170]}]}),
    "music_combat": dict(to=M, n=1, loop=True, cross=0.05, gain=-2, squeeze=4, **{"from": ["KOHLE_UND_STAHL"]}),
    "music_boss": dict(to=M, n=1, loop=True, cross=0.05, gain=-1.5, squeeze=4, **{"from": ["western_rock-metal_song"]}),
    "amb_camp": dict(to=A, n=1, loop=True, cross=4, **{"from": [[dict(f="fireplace-sound-loop/fire", loop=74, db=-2), dict(f="windy_ambiance_0", cut=[0, 74], db=-9, lp=800)]]}),
    "amb_day": dict(to=A, n=1, loop=True, cross=4, gain=-2, **{"from": [[dict(f="Forest 2.wav", cut=[0, 72]), dict(f="windy_ambiance_0", cut=[8, 80], db=-7, lp=900)]]}),
    "amb_night": dict(to=A, n=1, loop=True, cross=4, gain=-4, **{"from": [[dict(f="crickets_1", loop=74, lp=4500, db=-9), dict(f="windy_ambiance_0", cut=[14, 88], lp=600)]]}),
    # the weather of the region (Raid/Weather): beds that play over the one of the map, and the thunder of the storm
    "rain_drizzle": dict(to=A, n=1, loop=True, cross=3, gain=-3, lp=6500, denoise=0, **{"from": ["loop/4.ogg"]}),
    "rain_steady": dict(to=A, n=1, loop=True, cross=3, denoise=0, **{"from": ["loop/3.ogg"]}),
    "rain_storm": dict(to=A, n=1, loop=True, cross=3, gain=2, denoise=0, **{"from": ["loop/2.ogg"]}),
    "blizzard_wind": dict(to=A, n=1, loop=True, cross=4, gain=-1, **{"from": [dict(f="windy_ambiance_0", cut=[6, 66])]}),
    "thunder_roll": dict(to=L, n=4, max=7, gain=-4, low=28, slow=True, airy=True, denoise=0, lp=900, **{"from": ["sfx100v2_thunder_01"] + cuts("Dark_Rainy_Night", (33.5, 40.5), (51.5, 58.5), (89.5, 96.5))}),
    "amb_industrial": dict(to=A, n=1, loop=True, cross=3, gain=-3, **{"from": cuts("factory-ambiance/Factory", (10, 70))}, lp=1800),
}

# ---- Kestrel Quarry
QUARRY = {
    "blast_horn": dict(to=L, n=2, max=1.5, gain=-4, slow=True, airy=True, **{"from": cuts("theircoming_0", (0, 2.4), (3.4, 5.8))}, lp=1800),
    "quarry_siren": dict(to=L, n=1, max=5.5, gain=-6, slow=True, airy=True, **{"from": cuts("siren_0", (26.1, 32.0))}, lp=1500, pitch=-6),
    "quarry_blast": dict(to=L, n=3, max=3.6, low=28, gain=3, **{"from": [[dict(f="explosions-4/explosion1_0", lp=3500), dict(f="Muffled_Distant_Explosion", at=0.05, db=-2), dict(f="bfh1_rock_breaking_01", at=0.25, db=-9)], [dict(f="Chunky_Explosion", lp=3000), dict(f="Muffled_Distant_Explosion", at=0.08, db=-2), dict(f="stones_03", at=0.4, db=-9)], [dict(f="cannon_hit_1.ogg", lp=3500, pitch=-3), dict(f="Muffled_Distant_Explosion", db=-1), dict(f="bfh1_rock_breaking_02", at=0.3, db=-9)]]}),
    "rubble_fall": dict(to=L, n=3, max=2.8, gain=-4, slow=True, airy=True, **{"from": [[dict(f="stones_0%d" % a), dict(f="stones_0%d" % b, at=[0.25, 0.7], db=-2, pitch=-3), dict(f="bfh1_rock_falling_0%d" % c, at=[0.45, 0.95], db=-4), dict(f="stones_0%d" % a, at=1.2, db=-6, pitch=2)] for a, b, c in ((1, 3, 1), (2, 1, 3), (3, 2, 5))]}, lp=5000),
    "blast_plunger": dict(to=L, n=2, max=0.8, gain=-5, **{"from": [[dict(f="workshop - ratchet1", cut=[0, 0.4], db=-5, lp=4500), dict(f="lightclunk1", at=0.35)], [dict(f="workshop - ratchet1", cut=[1, 1.4], db=-5, lp=4500), dict(f="mechanical-sounds/clank1", at=0.35)]]}),
    "ropeway_run": dict(to=L, n=2, max=2.6, gain=-9, slow=True, airy=True, **{"from": [[dict(f="winch - Marker #8", cut=[c, c + 2.2], lp=2600, pitch=-4, **{"in": 0.3, "out": 0.5}), dict(f="bowling_roll-nofadeout", cut=[0.3, 2.6], db=-3, **{"in": 0.3, "out": 0.6})] for c in (0.1, 1.2)]}),
    "ropeway_dock": dict(to=L, n=2, max=1.2, gain=-4, **{"from": [[dict(f="clang - Marker #6.wav", cut=[0, 1.2], out=0.9), dict(f="metal_10", db=-4)], [dict(f="clang - Marker #8.wav", cut=[0, 1.2], out=0.9), dict(f="metal_07", db=-4)]]}),
    "crusher_lever": dict(to=L, n=1, max=0.6, gain=-4, **{"from": ["mechanical-sounds/clank1"]}, pitch=-4),
    "crusher_start": dict(to=L, n=1, max=2.4, gain=-4, slow=True, airy=True, **{"from": [[dict(f="Car_Engine_Start_Up", pitch=-9, lp=1500, cut=[0, 1.3], out=0.4), dict(f="loop_generator_1", cut=[0, 1.9], at=0.5, **{"in": 0.7, "out": 0.7})]]}),
    "crusher_run": dict(to=L, n=2, max=1.8, gain=-7, slow=True, airy=True, **{"from": [[dict(f="loop_generator_1", cut=[c, c + 1.8], **{"in": 0.15, "out": 0.25}), dict(f="workshop - machine", cut=[c + 3, c + 4.8], db=-10, lp=2500, **{"in": 0.15, "out": 0.25})] for c in (0.5, 2.5)]}),
    "crusher_bite": dict(to=L, n=3, max=0.7, gain=-6, **{"from": [[dict(f="bfh1_rock_breaking_0%d" % k, pitch=-3), dict(f="metal_%s" % m, db=-4, pitch=-4)] for k, m in ((1, "10"), (2, "07"), (3, "09"))]}, lp=4000),
    "rock_crack": dict(to=L, n=2, max=0.9, gain=-3, **{"from": [[dict(f="bfh1_rock_breaking_03", pitch=-4), dict(f="wood_cracking_04", pitch=-6, db=-5), dict(f="stones_04", at=0.3, db=-6)], [dict(f="bfh1_rock_breaking_02", pitch=-5), dict(f="wood_cracking_02", pitch=-7, db=-5), dict(f="stones_04", at=0.35, db=-6, pitch=-2)]]}),
    "rock_roll": dict(to=L, n=2, max=2.2, gain=-2, slow=True, airy=True, low=35, **{"from": [[dict(f="bang_03", lp=500, db=-3), dict(f="bowling_roll-nofadeout", cut=[c, c + 2], lp=1500, **{"in": 0.05, "out": 1.0}), dict(f="stones_0%d" % k, at=0.2, db=-6)] for c, k in ((0.2, 1), (1.0, 3))]}),
    # a falcon lives between 2 and 8 kHz ("bright"), so it stays well below the other sounds
    "kestrel_call": dict(to=L, n=3, max=2.2, gain=-9, slow=True, bright=True, denoise=30, low=1200, air=0.3, **{"from": cuts("kestrel_318390888", (1.7, 3.5), (14.9, 16.8), pitch=-1) + cuts("kestrel_229199812", (4.6, 6.5), pitch=-1)}, lp=6500),
    "kestrel_cry": dict(to=L, n=1, max=2.6, gain=-9, slow=True, bright=True, denoise=30, low=1200, air=0.5, **{"from": cuts("kestrel_318390888", (18.75, 20.8), pitch=-2)}, lp=5500),
    "kestrel_rise": dict(to=L, n=2, max=0.9, gain=-8, slow=True, airy=True, **{"from": [[dict(f="cloth%d.ogg" % k, cut=[0, 0.16], out=0.08, at=[0, 0.11, 0.21, 0.31, 0.42, 0.54], hp=300)] for k in (2, 4)]}, lp=4000),
    "lake_drain": dict(to=L, n=1, max=6, gain=-6, slow=True, airy=True, **{"from": [[dict(f="sfx100v2_loop_water_02", cut=[0, 6], pitch=-5, **{"in": 0.8, "out": 2}), dict(f="water_boiling", cut=[0, 4], at=1, pitch=-8, db=-3, **{"in": 0.8, "out": 1.5})]]}, lp=3000),
    "lake_fill": dict(to=L, n=1, max=6, gain=-6, slow=True, airy=True, **{"from": [[dict(f="sfx100v2_loop_water_03", cut=[0, 6.2], pitch=-3, **{"in": 1.2, "out": 2.2})]]}, lp=3200),
    "truck_horn": dict(to=L, n=2, max=2.6, gain=-3, slow=True, airy=True, **{"from": cuts("theircoming_0", (0, 3.2), (3.4, 6.6))}, lp=1900, pitch=2),
    "truck_engine": dict(to=L, n=2, max=4.4, gain=-3, slow=True, airy=True, **{"from": [[dict(f=f, cut=[c, c + 4.2], pitch=-3, **{"in": 1.1, "out": 1.7})] for f, c in (("engine_sound.mp3", 6), ("engine_sound_1.mp3", 9))]}),
    "truck_crash": dict(to=L, n=1, max=3.4, low=30, gain=1, **{"from": [[dict(f="ship_ram_ship_shortened", cut=[0, 3.2], out=1.4), dict(f="clang - Marker #10.wav", at=0.15, db=-3, cut=[0, 2.4], out=1.2), dict(f="stones_03", at=0.9, db=-6), dict(f="stones_01", at=1.5, db=-9)]]}),
    "shift_whistle": dict(to=L, n=1, max=2.6, gain=-8, slow=True, airy=True, shrill=-8, **{"from": [[dict(f="steamwhistle_0", cut=[0, 1.0], out=0.35), dict(f="steamwhistle_0", at=0.75, pitch=-4, cut=[0, 1.6], out=0.5)]]}, lp=3000),
}
SOUNDS.update(QUARRY)

# ---- shots: real recordings, one shot each. near = beside the barrel, wide = from some distance with the air around it
GUNS = {
    #            near takes                                              length  semitones  gain
    "pistol": (("X_39P", 1.41, 6.45, 10.68), ("F_47P", 0.33, 4.42), 0.55, 0, -2),
    "revolver": (("V_27P", 0.80, 6.23), ("A_42P", 0.94, 5.01), 0.8, -2, -1.5),
    "smg": (("G_31P", 0.31, 3.50, 6.74), ("P_30P", 0.97, 4.39), 0.72, -1, -4.5),
    "rifle": (("C_28P", 0.61, 3.26, 6.03, 9.17), ("D_32P", 0.70,), 0.6, 0, -2.5),
    "lmg": (("U_14P", 3.58, 6.77, 10.23, 13.32, 16.81), None, 0.6, -2, -2.5),
    "shotgun": (("O_21P", 0.43, 3.47), ("K_22P", 0.84, 7.46), 0.95, 0, -1),
    "sawedoff": (("N_30P", 1.70, 4.97), ("H_21P", 0.46, 3.08), 0.85, -2, -1),
    "sniper": (("M_21P", 1.03, 5.03, 9.17, 14.16), ("W_29P", 0.58), 1.4, -1, -1),
}
FAR = {"pistol": ("X_31P", 1.08, 5.25), "revolver": ("V_22P", 0.67, 5.51), "smg": ("G_20P", 0.34, 2.26, 5.27), "rifle": ("C_31P", 0.35, 4.42), "lmg": ("U_19P", 2.62, 8.03, 12.81),
       "shotgun": ("O_17P", 0.69, 3.71), "sawedoff": ("N_26P", 0.78, 4.58, 7.96), "sniper": ("M_26P", 1.14, 6.11, 10.76)}


def bodied(kind, *groups):
    """The crack from beside the barrel, the body and the tail from the same gun recorded further away: alone the near take
    has a hole between the crack and the echo from the trees."""
    near = [(g[0], t) for g in groups if g for t in g[1:]]
    wide = [(FAR[kind][0], t) for t in FAR[kind][1:]]
    return [[dict(f=f, cut=[t - 0.03, t + 0.17], out=0.12, denoise=0), dict(f=wide[i % len(wide)][0], cut=[wide[i % len(wide)][1] - 0.03, wide[i % len(wide)][1] + 1.9], db=-6, lp=6500, denoise=0, out=0.5)]
            for i, (f, t) in enumerate(near)]


def takes(*groups):
    return [c for g in groups if g for t in g[1:] for c in cuts(g[0], (t - 0.03, t + 1.9))]


for kind, (a, b, length, semi, gain) in GUNS.items():
    SOUNDS["shot_" + kind] = dict(to=W, n=5 if b or len(a) > 4 else 4, max=length, pitch=semi, gain=gain, snap=20, lp=10000, low=45, shrill=-7, squeeze=7, denoise=0, air=0.22, **{"from": bodied(kind, a, b)})
    SOUNDS["shot_" + kind + "_far"] = dict(to=W, n=3, max=1.8, pitch=semi, gain=gain - 8, far=1.1, cut=900, low=40, slow=True, airy=True, **{"from": takes(FAR[kind])})

SOUNDS["shot_energy"] = dict(to=W, n=4, max=0.5, gain=-3, snap=20, airy=True, shrill=-8, lp=6000, **{"from": [[dict(f="F_47P", cut=[0.31, 0.9], db=-3, lp=1800), dict(f="sci-fi-sfx/shoot_01", db=-4, pitch=p), dict(f="electricity-game-sound-pack/groundhit", db=-8, pitch=p)] for p in (-5, -6, -4, -7)]})
SOUNDS["shot_railgun"] = dict(to=W, n=4, max=1.3, gain=-1, slow=True, airy=True, shrill=-8, lp=6000, **{"from": [[dict(f="electricity-game-sound-pack/powerup", cut=[1.2, 1.5], db=-14, pitch=p, lp=3000, out=0.02), dict(f="M_21P", cut=[1.02, 2.3], at=0.22, lp=3500, pitch=-3, out=0.6), dict(f="electricity-game-sound-pack/hit.wav", at=0.22, db=-7, pitch=p - 3)] for p in (0, -1, 1, -2)]})
SOUNDS["shot_energy_far"] = dict(to=W, n=3, max=1.4, gain=-11, far=0.9, cut=1100, slow=True, airy=True, **{"from": SOUNDS["shot_energy"]["from"][:3]})
SOUNDS["shot_railgun_far"] = dict(to=W, n=3, max=1.9, gain=-10, far=1.1, cut=900, slow=True, airy=True, **{"from": SOUNDS["shot_railgun"]["from"][:3]})

# ---- Rust Harbor
SOUNDS.update({
    # the boat
    "boat_start": dict(to=L, n=2, max=1.9, gain=-5, slow=True, airy=True, lp=3800, **{"from": [[dict(f="Car_Engine_Start_Up", pitch=p, lp=3000), dict(f="splash_12", at=0.5, db=-15, lp=3000)] for p in (3, 2)]}),
    "boat_engine": dict(to=L, n=1, loop=True, cross=0.6, gain=-10, **{"from": [[dict(f="steamboat_engine", loop=6, pitch=5, lp=1800), dict(f="loop_water_02", loop=6, db=-13, lp=2200)]]}),
    "boat_bump": dict(to=L, n=3, max=0.8, gain=-5, lp=2600, airy=True, **{"from": [[dict(f="wood_hit_0%d" % k, pitch=-5), dict(f="splash_1%d" % s, at=0.05, db=-13, lp=3000)] for k, s in ((3, 0), (7, 4), (9, 5))]}),
    "boat_moor": dict(to=L, n=2, max=1.6, gain=-6, slow=True, airy=True, lp=3500, **{"from": [[dict(f="qubodupImpactWood", pitch=-4), dict(f="creak%d.ogg" % k, at=0.25, db=-6, pitch=-3), dict(f="splash_12", at=0.1, db=-12, lp=3000)] for k in (1, 3)]}),
    "splash_body": dict(to=L, n=3, max=1.6, gain=-1, slow=True, airy=True, lp=5000, **{"from": [[dict(f="sfx/splash_%02d" % a, pitch=-4), dict(f="sfx/splash_%02d" % b, at=0.1, db=-4, pitch=-2), dict(f="bubble_0%d" % c, at=0.6, db=-11)] for a, b, c in ((1, 5, 1), (7, 4, 3), (11, 3, 2))]}),
    # harpoon, water cannon, nets
    "harpoon_shot": dict(to=W, n=3, max=1.3, gain=-3, slow=True, airy=True, lp=6000, **{"from": [[dict(f="cannon_0%d" % k, pitch=-1, lp=3500), dict(f="metal_spring_01", at=0.03, db=-9, pitch=-4), dict(f="swishes/*swish-7.wav", at=0.08, db=-7, pitch=-5)] for k in (1, 3, 5)]}),
    "harpoon_hit": dict(to=I, n=3, max=0.9, shrill=-8, lp=5000, **{"from": [[dict(f="qubodupImpactMetal", pitch=p), dict(f="wood_hit_03", db=-4, pitch=-4)] for p in (-4, -2, -6)]}),
    "harpoon_load": dict(to=W, n=2, gain=-9, max=0.9, slow=True, **{"from": [[dict(f="metalLatch", pitch=-3), dict(f="lock_open_01", at=0.28, db=-4, pitch=-3)], [dict(f="lock_open_01", pitch=-4), dict(f="metalLatch", at=0.3, db=-3, pitch=-4)]]}),
    "water_cannon": dict(to=L, n=1, loop=True, cross=0.8, gain=-7, **{"from": [[dict(f="loop_water_02", loop=6, pitch=-3, lp=2600), dict(f="loop_water_03", loop=6, db=-4, lp=1800, pitch=-5), dict(f="pump_01", loop=6, db=-11, lp=900)]]}),
    "water_cannon_end": dict(to=L, n=2, max=1.6, gain=-7, slow=True, airy=True, lp=3000, **{"from": [[dict(f="loop_water_02", cut=[c, c + 0.9], pitch=-3, out=0.8), dict(f="bubble_0%d" % k, at=0.9, db=-9), dict(f="bubble_02", at=1.2, db=-13)] for c, k in ((0.5, 1), (3, 3))]}),
    "harbor_gun_mount": dict(to=L, n=2, max=0.7, gain=-7, shrill=-8, lp=4500, **{"from": [[dict(f="metalLatch", pitch=-5), dict(f="handleSmallLeather.ogg", at=0.1, db=-5)], [dict(f="metal_interaction2", pitch=-4), dict(f="handleSmallLeather2.ogg", at=0.1, db=-5)]]}),
    "net_rope_cut": dict(to=L, n=2, max=0.6, gain=-4, airy=True, lp=5000, **{"from": [[dict(f="wood_cracking_0%d" % k, cut=[0, 0.3], out=0.1), dict(f="swishes/*swish-9.wav", at=0.06, db=-5, pitch=-3)] for k in (1, 3)]}),
    "fish_net_fall": dict(to=L, n=2, max=1.5, gain=1, slow=True, airy=True, lp=3600, **{"from": [[dict(f="qubodupImpactMeat01", pitch=-6), dict(f="slime_%02d" % a, at=0.04, db=-3, pitch=-5), dict(f="slime_%02d" % b, at=0.18, db=-6, pitch=-3), dict(f="sfx/splash_05", at=0.05, db=-6, pitch=-5), dict(f="slime_12", at=[0.5, 0.75], db=-12)] for a, b in ((9, 10), (3, 13))]}),
    "fish_flop": dict(to=L, n=4, max=0.4, gain=-9, lp=4000, **{"from": ["slime_12", "slime_11", "slime_06", "slime_02"]}, pitch=1),
    # the great tank
    "tank_crack": dict(to=L, n=3, max=0.9, gain=-3, shrill=-9, airy=True, lp=2600, **{"from": [[dict(f="bfh1_glass_hit_0%d" % a, pitch=-9), dict(f="wood_cracking_0%d" % b, at=0.03, db=-4, pitch=1)] for a, b in ((1, 2), (2, 4), (1, 1))]}),
    "tank_burst": dict(to=L, n=1, max=2.6, gain=2, low=35, slow=True, airy=True, shrill=-7, **{"from": [[dict(f="glass_breaking.wav", pitch=-4), dict(f="bfh1_glass_breaking_03", at=0.05, db=-4, pitch=-6), dict(f="dull-explosion/", db=-6, lp=400), dict(f="sfx/splash_01", at=0.15, db=-3, pitch=-7), dict(f="bfh1_glass_falling_02", at=0.7, db=-10, pitch=-2)]]}),
    "tank_flood": dict(to=L, n=1, max=3.0, gain=-2, low=35, slow=True, airy=True, lp=3000, **{"from": [[dict(f="sfx/splash_01", pitch=-8), dict(f="sfx/splash_07", at=0.25, db=-2, pitch=-7), dict(f="sfx/splash_11", at=0.7, db=-4, pitch=-6), dict(f="loop_water_02", cut=[0, 2.6], pitch=-4, db=-6, out=1.9), dict(f="sfx/splash_04", at=1.3, db=-9, pitch=-4)]]}),
    "lighthouse_on": dict(to=L, n=1, max=2.2, gain=-6, slow=True, airy=True, lp=3500, **{"from": [[dict(f="sfx100v2_switch_01", pitch=-5), dict(f="metalLatch", at=0.12, db=-4, pitch=-6), dict(f="buzz_0", at=0.3, db=-13, lp=700, **{"in": 0.4, "out": 0.6}), dict(f="bell_ding1.wav", at=0.9, db=-14, pitch=-7, lp=2000)]]}),
    # she is back, the ghost liner, the waterspout
    "whale_song": dict(to=L, n=2, max=5.5, gain=-3, slow=True, airy=True, low=40, denoise=26, lp=1800, far=1.2, cut=1500, **{"from": cuts("whale_ak52", (1.0, 6.0), (7.5, 12.5), pitch=-2)}),
    "whale_breach": dict(to=L, n=1, max=2.8, gain=3, low=30, slow=True, airy=True, lp=4200, **{"from": [[dict(f="sfx/splash_01", pitch=-9), dict(f="sfx/splash_07", at=0.12, db=-2, pitch=-7), dict(f="steam hisses - Marker #1", at=0.35, db=-9, lp=1600, pitch=-7, cut=[0, 1.0], out=0.8), dict(f="earthquake", db=-9, lp=200, cut=[0, 2.0], out=1.4)]]}),
    "whale_slap": dict(to=L, n=1, max=3.2, gain=4, low=28, slow=True, airy=True, lp=3800, **{"from": [[dict(f="dull-explosion/", lp=450), dict(f="sfx/splash_01", db=-1, pitch=-10), dict(f="sfx/splash_05", at=0.1, db=-3, pitch=-8), dict(f="sfx/splash_11", at=0.5, db=-6, pitch=-6), dict(f="sfx/splash_13", at=1.0, db=-11, pitch=-4)]]}),
    "wave_run": dict(to=L, n=1, max=3.4, gain=-1, low=35, slow=True, airy=True, lp=2600, **{"from": [[dict(f="sfx/splash_07", pitch=-9, **{"in": 0.3}), dict(f="loop_water_02", cut=[0, 3.2], pitch=-5, db=-4, out=2.2, **{"in": 0.5}), dict(f="sfx/splash_04", at=0.8, db=-5, pitch=-7), dict(f="bubble_01", at=[1.9, 2.3], db=-14)]]}),
    "liner_bell": dict(to=L, n=1, max=3.2, gain=-5, slow=True, airy=True, lp=3200, far=1.0, cut=2200, **{"from": [[dict(f="bell_03", pitch=-5)]]}),
    "liner_horn": dict(to=L, n=1, max=4.2, gain=1, low=35, slow=True, airy=True, lp=1300, **{"from": [[dict(f="theircoming3_0", cut=[0, 3.2], pitch=-7, out=1.0), dict(f="theircoming3_0", cut=[0, 3.2], pitch=-12, db=-3, out=1.0)]]}),
    "liner_waltz": dict(to=L, n=1, loop=True, cross=0.5, gain=-9, **{"from": [[dict(f="musicbox1_spooky_waltz", cut=[20, 29], pitch=-3, lp=2600, hp=250, denoise=0)]]}),
    "liner_gangway": dict(to=L, n=1, max=2.0, gain=-2, slow=True, airy=True, lp=4000, **{"from": [[dict(f="chain_01"), dict(f="chain_03", at=0.45, db=-3), dict(f="qubodupImpactWood", at=1.0, pitch=-6), dict(f="wood_hit_03", at=1.08, db=-4, pitch=-6)]]}),
    "spout_run": dict(to=L, n=1, loop=True, cross=0.8, gain=-5, low=40, **{"from": [[dict(f="wind_woosh_loop", loop=4, pitch=-4, lp=1500), dict(f="loop_water_03", loop=4, db=-5, pitch=-4, lp=2200), dict(f="rolling", loop=4, db=-9, lp=500, pitch=-5)]]}),
    "fish_slap": dict(to=L, n=4, max=0.5, gain=-4, lp=4200, **{"from": [[dict(f="qubodupImpactMeat0%d" % a, pitch=2), dict(f="slime_%02d" % b, at=0.02, db=-5)] for a, b in ((1, 12), (2, 11), (1, 6), (2, 4))]}),
    # the fire barge
    "barge_fire": dict(to=L, n=1, loop=True, cross=0.8, gain=-6, **{"from": [[dict(f="fireplace-sound-loop/fire.wav", cut=[3, 10], denoise=0, lp=6000), dict(f="tree_creak.flac", cut=[0.5, 3.0], at=1.2, db=-12, pitch=-4, lp=1500, out=0.6, **{"in": 0.3})]]}),
    "barrel_blast": dict(to=L, n=3, max=1.8, gain=2, low=32, slow=True, lp=5000, **{"from": [[dict(f="cannon_0%d" % a, pitch=-3), dict(f="dull-explosion/", db=-3, lp=900), dict(f="clang - Marker #10.wav", at=0.06, db=-14, cut=[0, 1.0], out=0.6)] for a in (2, 4, 5)]}),
    "barge_blast": dict(to=W, n=1, max=3.6, low=28, slow=True, airy=True, **{"from": [[dict(f="Chunky_Explosion"), dict(f="ship_ram_ship_shortened", at=0.15, db=-7, cut=[0, 2.6], out=1.4), dict(f="sfx/splash_01", at=0.6, db=-6, pitch=-8), dict(f="sfx/splash_11", at=1.1, db=-10, pitch=-6)]]}),
    "fire_hiss": dict(to=L, n=2, max=1.5, gain=-7, slow=True, airy=True, lp=3200, **{"from": [[dict(f="steam hisses - Marker #1", cut=[0, 1.3], out=1.0, pitch=p, lp=3200), dict(f="sfx/splash_12", db=-6, pitch=-3)] for p in (-3, -5)]}),
    # Anchor Street and the jungle
    "neon_on": dict(to=L, n=2, max=1.3, gain=-9, slow=True, airy=True, lp=4000, **{"from": [[dict(f="sfx100v2_switch_01"), dict(f="buzz_0", cut=[0, 0.09], at=[0.1, 0.27], db=-8, lp=1800), dict(f="buzz_0", at=0.42, db=-11, lp=900, pitch=p, out=0.6), dict(f="glass_01", at=0.42, db=-16, pitch=5)] for p in (0, 2)]}),
    "jukebox_song": dict(to=L, n=1, loop=True, cross=0.5, gain=-7, **{"from": [[dict(f="musicbox4_happy_polka", cut=[12, 21], pitch=-2, lp=4500, hp=180, denoise=0)]]}),
    "karaoke_safe": dict(to=L, n=1, max=2.2, gain=-3, slow=True, lp=3800, shrill=-8, **{"from": [[dict(f="winch - Marker #3", cut=[0, 0.8], out=0.2, db=-5), dict(f="UnlockDoor.wav", at=0.75, db=-3, pitch=-5), dict(f="iron_door_0", at=1.0, pitch=-3, cut=[0, 1.6], out=0.8)]]}),
    "bloom_grow": dict(to=L, n=2, max=3.0, gain=-3, slow=True, airy=True, lp=3000, **{"from": [[dict(f="tree_creak.flac", cut=[c, c + 2.6], pitch=-5, out=0.9), dict(f="rustle%02d" % r, at=[0.4, 1.1, 1.7], db=-8, pitch=-4)] for c, r in ((0.3, 10), (3.2, 5))]}),
    "bloom_open": dict(to=L, n=3, max=0.9, gain=-5, slow=True, airy=True, lp=3800, **{"from": [[dict(f="cloth%d.ogg" % k, pitch=-3), dict(f="bubble_0%d" % b, at=0.08, db=-4, pitch=-3), dict(f="rustle09", at=0.1, db=-8)] for k, b in ((1, 1), (2, 3), (4, 2))]}),
    "fruit_spit": dict(to=L, n=3, max=0.5, gain=-3, lp=4500, **{"from": [[dict(f="bubble_0%d" % b, pitch=p), dict(f="spit_01", at=0.01, db=-9)] for b, p in ((2, -4), (3, -2), (1, -5))]}),
    "fruit_eat": dict(to=L, n=3, max=0.6, gain=-8, lp=4500, **{"from": ["eat_01", "eat_04", "eat_02"]}),
    "pilot_boat_run": dict(to=L, n=1, max=5.0, gain=-3, slow=True, airy=True, lp=1700, **{"from": [[dict(f="steamboat_engine", cut=[0, 5], pitch=2, out=2.0, **{"in": 1.2}), dict(f="loop_water_02", cut=[0, 5], db=-12, out=2.0, **{"in": 1.2})]]}),
    "sub_rise": dict(to=L, n=1, max=4.0, gain=0, low=32, slow=True, airy=True, lp=2600, **{"from": [[dict(f="loop_bubbles_1", cut=[0, 1.8], pitch=-6, db=-5, out=0.6, **{"in": 0.5}), dict(f="sfx/splash_07", at=1.2, pitch=-9), dict(f="loop_water_03", at=1.4, cut=[0, 2.4], db=-7, pitch=-4, out=1.6), dict(f="tree_creak.flac", at=1.0, cut=[1, 2.6], db=-13, pitch=-9, out=0.6)]]}),
    # places
    "harbor_hull_groan": dict(to=L, n=3, max=4.0, gain=-9, low=35, slow=True, airy=True, lp=1100, **{"from": [[dict(f="tree_creak.flac", cut=[a, a + 2.4], pitch=-10, out=1.0, **{"in": 0.3})] for a in (0.2, 2.2, 3.9)]}),
    "harbor_water_lap": dict(to=L, n=4, max=1.8, gain=-14, slow=True, airy=True, lp=2400, **{"from": [[dict(f="sfx/splash_%02d" % a, pitch=-3, **{"in": 0.08}), dict(f="sfx/splash_%02d" % b, at=0.6, db=-6, pitch=-5), dict(f="bubble_03", at=1.0, db=-10)] for a, b in ((12, 6), (13, 15), (14, 9), (15, 12))]}),
    "harbor_buoy_bell": dict(to=L, n=3, max=3.4, gain=-14, slow=True, airy=True, lp=2400, far=1.0, cut=1700, **{"from": [[dict(f="bell_03", pitch=p), dict(f="bell_03", at=d, db=-7, pitch=p)] for p, d in ((-2, 0.9), (-2.2, 1.3), (-1.8, 0.6))]}),
    "harbor_neon_buzz": dict(to=L, n=2, max=1.4, gain=-18, slow=True, airy=True, lp=1400, **{"from": [[dict(f="buzz_0", cut=[0, 0.12], at=[0, 0.2], db=-3, pitch=-2), dict(f="buzz_0", at=0.45, pitch=-3 + p, out=0.5)] for p in (0, 1)]}),
    "harbor_karaoke_waits": dict(to=L, n=1, max=4.6, gain=-14, slow=True, airy=True, lp=2600, **{"from": cuts("musicbox4_happy_polka", (12, 16), pitch=-4)}),
    "harbor_tank_bubbles": dict(to=L, n=2, max=3.2, gain=-15, slow=True, airy=True, lp=1500, **{"from": [[dict(f="loop_bubbles_%s" % f, cut=[0, 2.6], pitch=-4, out=1.2, **{"in": 0.5})] for f in ("1", "02")]}),
    "harbor_whale_song": dict(to=L, n=2, max=5.0, gain=-15, slow=True, airy=True, low=40, lp=1200, denoise=26, far=1.3, cut=900, **{"from": cuts("whale_ak52", (3.0, 7.0), (9.0, 13.0), pitch=-3)}),
    "harbor_box_ping": dict(to=L, n=3, max=0.7, gain=-15, shrill=-9, lp=3000, airy=True, **{"from": ["workshop - dull ping.wav", {"f": "pings and scrapes - Marker #25", "pitch": -6}, {"f": "pings and scrapes - Marker #26", "pitch": -7}]}),
    "harbor_wreck_moan": dict(to=L, n=2, max=4.5, gain=-13, low=35, slow=True, airy=True, lp=900, **{"from": [[dict(f="tree_creak.flac", cut=[c, c + 2.6], pitch=-12, out=1.4, **{"in": 0.5}), dict(f="wind_woosh_loop", cut=[0, 3.5], db=-7, lp=600, out=1.8, **{"in": 1.0})] for c in (1.0, 3.6)]}),
    "harbor_jungle_birds": dict(to=L, n=5, max=2.6, gain=-14, slow=True, airy=True, bright=True, denoise=26, low=500, lp=6000, **{"from": [{"f": "Forest Birds/Forest Birds %d.wav" % k, "cut": [1, 3.4], "pitch": p} for k, p in ((2, -5), (4, -7), (5, -4), (7, -6), (9, -8))]}),
    "harbor_jungle_frogs": dict(to=L, n=2, max=2.4, gain=-16, slow=True, airy=True, lp=3200, **{"from": [{"f": "birdsCrickets/frog.wav", "pitch": p, "cut": [0, 2.4]} for p in (-3, -6)]}),
    "harbor_fruit_drop": dict(to=L, n=3, max=0.9, gain=-12, airy=True, slow=True, lp=3000, **{"from": [[dict(f="rustle%02d" % r, pitch=-2), dict(f="thud3", at=0.28, db=-2, pitch=-3)] for r in (10, 5, 9)]}),
})

# ---- The Dschungelmungel, Captain Peanut and Old Gertrude
SOUNDS.update({
    "peanut_call": dict(to=L, n=4, max=0.7, gain=-6, slow=True, airy=True, bright=True, lp=4200, shrill=-6, **{"from": [[dict(f="80-CC0-creature-SFX_0/%s" % f, pitch=p), dict(f="80-CC0-creature-SFX_0/%s" % f, at=0.2, pitch=p + 2, db=-3)] for f, p in (("cute_03", 1), ("weird_02", 4), ("cute_07", -1), ("alien_03", 3))]}),
    "peanut_squawk": dict(to=L, n=2, max=1.3, gain=-6, slow=True, airy=True, bright=True, lp=4200, shrill=-6, **{"from": [[dict(f="80-CC0-creature-SFX_0/scream_0%d" % k, pitch=5, lp=3500, db=-3), dict(f="cloth%d.ogg" % c, cut=[0, 0.14], out=0.07, at=[0.15, 0.27, 0.39, 0.52, 0.66], hp=250)] for k, c in ((1, 2), (2, 4))]}),
    "mungel_phase": dict(to=L, n=1, max=3.2, gain=2, low=30, slow=True, airy=True, lp=4000, **{"from": [[dict(f="roar_02", pitch=-4), dict(f="tree_creak.flac", cut=[0.5, 2.6], db=-5, pitch=-6, out=0.8), dict(f="wood_cracking_02", at=[0.2, 0.7], db=-6, pitch=-4), dict(f="rustle10", at=[0.3, 0.8, 1.3], db=-7, pitch=-4)]]}),
    "mungel_throw": dict(to=L, n=3, max=0.8, gain=-3, slow=True, airy=True, lp=4000, **{"from": [[dict(f="grunt_0%d" % g, pitch=-3), dict(f="swishes/*swish-%d.wav" % s, at=0.1, db=-4, pitch=-5)] for g, s in ((1, 7), (3, 9), (5, 4))]}),
    "mungel_coconut_burst": dict(to=L, n=4, max=0.7, gain=0, lp=4500, **{"from": [[dict(f="wood_hit_0%d" % a, pitch=3), dict(f="wood_cracking_0%d" % b, cut=[0, 0.4], out=0.2, at=0.02, db=-4), dict(f="slime_%02d" % c, at=0.03, db=-9)] for a, b, c in ((3, 1, 2), (5, 3, 4), (7, 2, 6), (9, 4, 11))]}),
    "mungel_golden_nut": dict(to=L, n=2, max=1.4, gain=-5, shrill=-8, slow=True, airy=True, lp=4500, **{"from": [[dict(f="bell_ding%d.wav" % k, pitch=-3), dict(f="wood_hit_03", db=-3, pitch=2)] for k in (2, 3)]}),
    "mungel_mango": dict(to=L, n=2, max=1.3, gain=-7, slow=True, airy=True, lp=4000, **{"from": [[dict(f="eat_0%d" % k), dict(f="bell_ding1.wav", at=0.25, db=-13, pitch=p)] for k, p in ((1, -2), (4, 0))]}),
    "mungel_stampede": dict(to=L, n=2, max=1.6, gain=1, low=32, slow=True, airy=True, lp=3000, **{"from": [[dict(f="monster_0%d" % k, pitch=-3), dict(f="thud3", at=[0.35, 0.6, 0.82, 1.0], pitch=-6, db=-2), dict(f="stones_01", at=[0.15, 0.5], db=-9, pitch=-4)] for k in (2, 5)]}),
    "mungel_slip": dict(to=L, n=2, max=1.0, gain=-4, slow=True, airy=True, lp=3500, shrill=-8, **{"from": [[dict(f="slime_%02d" % k, pitch=4), dict(f="swishes/*swish-4.wav", at=0.08, db=-3, pitch=2), dict(f="slime_09", at=0.3, db=-6, pitch=-2)] for k in (8, 13)]}),
    "mungel_swing": dict(to=L, n=2, max=1.9, gain=-2, slow=True, airy=True, lp=3200, **{"from": [[dict(f="tree_creak.flac", cut=[c, c + 1.4], pitch=-2, db=-3, out=0.6), dict(f="whoosh2_0.wav", at=0.4, pitch=-6)] for c in (0.4, 3.0)]}),
    "mungel_liana_snaps": dict(to=L, n=2, max=0.8, gain=1, lp=4800, airy=True, **{"from": [[dict(f="wood_cracking_0%d" % k, pitch=-1), dict(f="swishes/*swish-9.wav", at=0.07, db=-4, pitch=-4)] for k in (2, 4)]}),
    "mungel_land": dict(to=L, n=3, max=1.4, gain=4, low=28, lp=2200, **{"from": [[dict(f="thud3", pitch=-8), dict(f="dull-explosion/", db=-6, lp=350), dict(f="bfh1_rock_falling_02", at=0.08, db=-10, pitch=-5), dict(f="rustle10", at=0.1, db=-12)]] * 3}),
    "mungel_drum": dict(to=L, n=4, max=0.9, gain=4, low=28, lp=900, **{"from": [[dict(f="heartbeat_slow_0", cut=[0, 0.5], out=0.2, pitch=p), dict(f="thud3", pitch=p - 6), dict(f="qubodupImpactMeat01", db=-6, pitch=p - 5)] for p in (0, -1, 1, -2)]}),
    "mungel_roots": dict(to=L, n=3, max=1.3, gain=1, low=32, slow=True, airy=True, lp=3200, **{"from": [[dict(f="wood_cracking_0%d" % a, pitch=-6), dict(f="stones_0%d" % b, at=0.08, db=-4, pitch=-4), dict(f="bfh1_rock_breaking_03", at=0.2, db=-7, pitch=-5)] for a, b in ((1, 1), (3, 3), (4, 1))]}),
    "mungel_peels": dict(to=L, n=2, max=1.1, gain=-6, slow=True, airy=True, lp=3400, **{"from": [[dict(f="slime_%02d" % a, at=[0, 0.24, 0.5]), dict(f="slime_%02d" % b, at=[0.13, 0.37, 0.62], db=-3)] for a, b in ((12, 2), (6, 11))]}),
    "mungel_whip": dict(to=L, n=3, max=0.8, gain=1, slow=True, airy=True, lp=3800, shrill=-8, **{"from": [[dict(f="swishes/*swish-%d.wav" % s, pitch=-4), dict(f="wood_cracking_0%d" % k, cut=[0, 0.25], out=0.12, at=0.16, db=-1, pitch=1)] for s, k in ((7, 1), (9, 3), (4, 4))]}),
    "mungel_hug": dict(to=L, n=2, max=1.4, gain=-3, slow=True, airy=True, lp=2800, **{"from": [[dict(f="grunt_0%d" % g, pitch=-5), dict(f="handleSmallLeather.ogg", at=[0.15, 0.55], db=-3, pitch=-5), dict(f="creak1.ogg", at=0.3, db=-7, pitch=-5)] for g in (2, 4)]}),
    "mungel_vanish": dict(to=L, n=2, max=1.1, gain=-3, slow=True, airy=True, lp=4200, **{"from": [[dict(f="rustle%02d" % a, pitch=-3), dict(f="whoosh2_0.wav", db=-6, pitch=-3), dict(f="rustle%02d" % b, at=[0.25, 0.5], db=-4, pitch=-2)] for a, b in ((10, 9), (5, 12))]}),
    "mungel_pounce": dict(to=L, n=2, max=1.2, gain=1, slow=True, airy=True, lp=3600, **{"from": [[dict(f="rustle10", pitch=-2), dict(f="roar_0%d" % r, at=0.12, pitch=-3), dict(f="rustle09", at=0.2, db=-4)] for r in (1, 3)]}),
    "mungel_monsoon": dict(to=L, n=1, max=6.2, gain=-1, low=35, slow=True, airy=True, lp=2400, **{"from": [[dict(f="sfx/splash_01", pitch=-9), dict(f="loop_water_02", loop=5.8, pitch=-4, db=-3, out=2.4, **{"in": 0.3}), dict(f="loop_water_03", loop=5.8, pitch=-7, db=-5, lp=1200, out=2.4, **{"in": 0.3}), dict(f="sfx/splash_07", at=[0.9, 2.4, 3.7], db=-9, pitch=-7)]]}),
    "mungel_thunder": dict(to=L, n=2, max=4.5, gain=-5, low=28, slow=True, airy=True, lp=500, **{"from": [[dict(f="Muffled_Distant_Explosion", pitch=-5), dict(f="dull-explosion/", at=0.5, db=-5, pitch=-7, lp=300)], [dict(f="explosion_somewhere_far", pitch=-5), dict(f="dull-explosion/", at=0.7, db=-6, pitch=-8, lp=300)]]}),
    "mungel_vine_rises": dict(to=L, n=1, max=4.0, gain=2, low=28, slow=True, airy=True, lp=2000, **{"from": [[dict(f="earthquake", cut=[0, 3.4], db=-3, lp=260, out=1.6), dict(f="tree_creak.flac", cut=[0.3, 3.8], pitch=-8, out=1.4), dict(f="stones_03", at=[0.3, 1.1, 1.9], db=-9, pitch=-5)]]}),
    "mungel_vine_falls": dict(to=L, n=1, max=4.4, gain=3, low=28, slow=True, airy=True, lp=2600, **{"from": [[dict(f="tree_creak.flac", cut=[2.2, 4.6], pitch=-7, out=0.5), dict(f="wood_cracking_02", at=1.6, pitch=-6), dict(f="dull-explosion/", at=2.1, db=-3, lp=500), dict(f="wood_cracking_04", at=2.15, db=-3, pitch=-7), dict(f="rustle10", at=[2.2, 2.5, 2.9], db=-9, pitch=-4)]]}),
    "mungel_bulb_burst": dict(to=L, n=3, max=0.9, gain=2, lp=3600, airy=True, **{"from": [[dict(f="qubodupImpactMeat0%d" % a, pitch=-4), dict(f="slime_%02d" % b, at=0.02, pitch=-4), dict(f="sfx/splash_%02d" % c, at=0.05, db=-6, pitch=-2)] for a, b, c in ((1, 9, 6), (2, 10, 15), (1, 3, 14))]}),
    "mungel_grove_blooms": dict(to=L, n=1, max=5.0, gain=-7, slow=True, airy=True, lp=2600, **{"from": [[dict(f="musicbox3_sad_tune", cut=[0, 4.6], pitch=-3, out=2.0, denoise=0), dict(f="rustle09", at=[0.2, 0.9, 1.7, 2.6], db=-12, pitch=-3)]]}),
    "gertrude_snap": dict(to=L, n=2, max=1.0, gain=3, low=32, lp=3000, airy=True, **{"from": [[dict(f="wood_hit_03", pitch=-8), dict(f="qubodupImpactMeat01", pitch=-6, db=-2), dict(f="slime_%02d" % k, at=0.08, db=-3, pitch=-6)] for k in (9, 13)]}),
    "gertrude_spit": dict(to=L, n=2, max=1.4, gain=1, low=35, slow=True, airy=True, lp=3000, **{"from": [[dict(f="burp_0%d" % k, pitch=-6), dict(f="spit_0%d" % s, at=0.4, db=-3, pitch=-5), dict(f="slime_10", at=0.45, db=-4, pitch=-4)] for k, s in ((1, 1), (2, 2))]}),
})

# ---- keys and locked doors, the way out, the first start (feedback of 24 December 2026)
SOUNDS.update({
    "door_locked": dict(to=L, n=2, max=1.1, gain=-5, slow=True, airy=True, **{"from": [[dict(f="LockedDoorHandleJiggle.wav")], [dict(f="LockedDoorHandleJiggle.wav", pitch=-1.5)]]}),
    "key_unlock": dict(to=L, n=1, max=1.7, gain=-1, slow=True, airy=True, **{"from": [[dict(f="lock_and_door", cut=[1.9, 3.3], out=0.15), dict(f="UnlockDoor.wav", at=1.0, db=-2)]]}),
    "door_open": dict(to=L, n=3, max=1.2, gain=-4, slow=True, airy=True, **{"from": ["qubodup-DoorOpen01.flac", "qubodup-DoorOpen04.flac", "qubodup-DoorOpen06.flac"]}),
    # the little radio in a raider stronghold, twelve seconds, played again and again
    "fort_radio": dict(to=L, n=1, max=12.4, gain=-3, slow=True, airy=True, bright=True, low=400, denoise=0, air=0.0, **{"from": [[dict(f="wasteland_caravan", cut=[24, 36.3], hp=520, lp=2600, denoise=0, out=0.5, **{"in": 0.3})]]}),
    # the last bars of the orchestra on a blast
    "sting_extracted": dict(to=L, n=1, max=5.5, gain=6, low=28, slow=True, airy=True, bright=True, denoise=0, air=0.0, **{"from": [[dict(f="excitement", cut=[25.75, 29.7], denoise=0, out=0.25), dict(f="game_boom", db=-3, lp=900, denoise=0), dict(f="game_boom", at=3.05, db=-8, lp=500, denoise=0)]]}),
    # the second part of the trailer piece starts at full strength; 12 dB hotter, it plays without the output boost
    "sting_start": dict(to=L, n=1, max=14, gain=18, low=28, slow=True, airy=True, bright=True, denoise=0, air=0.0, **{"from": [[dict(f="generic_trailer", cut=[82.05, 95.0], denoise=0, out=5.0)]]}),
})

# ---- grenades, mines and suppressors. "game_" = our own finished sounds (Audio/Sfx) as raw material, "synth_beep" = two plain tones
SOUNDS.update({
    "shot_pistol_suppressed": dict(to=W, n=2, max=0.4, gain=-9, lp=3400, shrill=-8, airy=True, **{"from": [[dict(f="game_shot_pistol_01", cut=[0, 0.16], out=0.11, lp=1500, denoise=0), dict(f="game_steam_hiss_01", cut=[0.1, 0.24], out=0.12, db=-11, denoise=0), dict(f="game_reload_slide_01", at=0.05, db=-12, out=0.05, denoise=0)]] * 2}),
    "shot_smg_suppressed": dict(to=W, n=3, max=0.3, gain=-9, lp=3600, shrill=-8, airy=True, **{"from": [[dict(f="game_shot_smg_01", cut=[0, 0.12], out=0.08, lp=1800, denoise=0), dict(f="game_steam_hiss_01", cut=[0.1, 0.2], out=0.09, db=-12, denoise=0)]] * 3}),
    "shot_rifle_suppressed": dict(to=W, n=3, max=0.5, gain=-7, lp=2800, shrill=-8, airy=True, **{"from": [[dict(f="game_shot_rifle_01", cut=[0, 0.22], out=0.16, lp=1100, denoise=0), dict(f="game_steam_hiss_01", cut=[0.1, 0.28], out=0.16, db=-10, denoise=0)]] * 3}),
    "shot_sniper_suppressed": dict(to=W, n=2, max=0.7, gain=-5, lp=2200, shrill=-8, airy=True, **{"from": [[dict(f="game_shot_sniper_01", cut=[0, 0.34], out=0.26, lp=800, denoise=0), dict(f="game_steam_hiss_01", cut=[0.1, 0.34], out=0.2, db=-11, denoise=0)]] * 2}),
    "smoke_hiss": dict(to=L, n=1, max=3.2, gain=-4, slow=True, airy=True, lp=4200, shrill=-8, **{"from": [[dict(f="game_explosion_01", cut=[0, 0.22], out=0.16, lp=700, db=-3, denoise=0), dict(f="game_gas_leak_01", at=0.08, cut=[0, 3.0], out=1.6, db=-4, denoise=0)]]}),
    "flashbang_bang": dict(to=W, n=1, max=1.6, gain=-1, lp=5200, shrill=-6, airy=True, **{"from": [[dict(f="game_shot_rifle_01", cut=[0, 0.3], out=0.2, denoise=0), dict(f="game_explosion_01", cut=[0, 1.5], out=0.9, db=-3, hp=140, pitch=4, denoise=0)]]}),
    "decoy_ring": dict(to=L, n=2, max=1.0, gain=-3, slow=True, airy=True, bright=True, lp=5200, shrill=-6, **{"from": [[dict(f="game_furnace_bell_01", cut=[0, 0.16], out=0.1, pitch=p, denoise=0, at=[0, 0.07, 0.14, 0.21, 0.28, 0.35, 0.42, 0.49, 0.56, 0.63, 0.7])] for p in (9, 8)]}),
    "mine_arm": dict(to=L, n=1, max=0.7, gain=-9, slow=True, airy=True, bright=True, **{"from": [[dict(f="game_grenade_pin_01", cut=[0, 0.2], out=0.08, denoise=0), dict(f="synth_beep_a", at=0.28, db=-9, denoise=0), dict(f="synth_beep_b", at=0.44, db=-9, denoise=0)]]}),
    "charge_beep": dict(to=L, n=1, max=0.2, gain=-10, airy=True, bright=True, **{"from": [[dict(f="synth_beep_b", denoise=0)]]}),
    "sticky_attach": dict(to=L, n=2, max=0.45, gain=-5, airy=True, lp=3600, **{"from": [[dict(f="game_fish_slap_01", pitch=-2, denoise=0), dict(f="game_dry_fire_01", at=0.03, db=-10, denoise=0)]] * 2}),
})

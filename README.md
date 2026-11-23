# Evolution (Alpha)

Two couples wake in a cave on an island. They know nothing: not fire, not tools, not which berries kill.
You only watch. You can see what they think, what they discover, who is born and who dies, and whether
their knowledge survives them.

## What's new in 0.2

- **Real art**: photo-scanned rocks, logs, ferns and grass from Poly Haven; trees built from scanned bark and leaves;
  textured ground (grass, forest floor, sand, rock on cliffs, snow on peaks); a bigger island (8 m terrain detail)
  with real mountain chains; dense forests and grass around the camera.
- **Animated people**: rigged human bodies with motion-captured animations (walk, run, crouch, gather, chop, knap,
  spear fish, throw, sit, talk, sleep, die).
- **Real tools in hand**: spears, axes, flakes, hammer stones, torches, pots and bundles of sticks.
- **Animals**: deer and stags (plant-eaters), wolves and foxes (meat-eaters), fish in ponds and the sea.
- **Minds**: a log of everyone's thoughts, the story of how each idea formed, and a record of who made every tool,
  from what and how.
- **Language and intelligence**: invented words spread through the band, and speech grows from gestures to stories.
  Intelligence is part inherited and part shaped by upbringing.
- **Save and load**: named saves, quick save (F5) and quick load (F9), plus an autosave.

## What is simulated

- **The island**: about 4 × 4 km, with sea, beaches, grassland, forest, hills, mountains and fresh-water ponds.
  It has seasons, day and night, rain, storms and lightning that can set trees on fire.
- **Nature as materials**: flint, granite, limestone, obsidian, pyrite, copper ore, clay, sticks, logs, grass, fiber,
  reeds, berries (some poisonous), apples, nuts, roots, mushrooms (some deadly), wild grain, willow bark, deer, wolves,
  fish and shellfish. Every material has properties (hard, sharp, flammable, edible, toxic...).
- **No recipes are given**: curious, clever people try things with what they hold, and sometimes understand.
  There are 20 discoveries, from keeping fire and stone knapping to pottery, kilns, charcoal,
  copper smelting and planting.
- **Minds**: needs (hunger, thirst, tiredness, cold, fear, loneliness), personality, memory of places,
  beliefs about food, skills and relationships. Each person also has their own thoughts.
- **Culture**: knowledge spreads by watching, and by teaching at the evening fire. If everyone who knows a
  thing dies without passing it on, it is lost.
- **Life**: couples, pregnancy, babies who are carried and nursed, childhood, aging and death.
  Children inherit a mix of their parents' traits, and inbreeding has visible effects.
  When the band grows too big, a group leaves to found a new home.
- **Optional AI thoughts**: the game can download (into an `AI` folder next to Evolution.exe) a local Qwen3 model sized to your graphics card
  (1.7B / 4B / 8B) plus llama.cpp's server. It then writes each person's thoughts every evening.
  It needs no Ollama and no internet after the download.

## Run it

1. Install **Unity Hub** and **Unity 6 LTS (6000.0.84f1)** with the free Personal license.
2. In Unity Hub, click **Add → Add project from disk** and pick this folder.
3. On first open, the main scene is created automatically. Press **Play**.
4. To make the game: **Evolution → Build Windows EXE**. The game appears in `Build/`.
   To share it, zip the whole folder.

## Controls

| Key | Action |
|---|---|
| WASD / arrows, Q/E | fly, down/up |
| Right mouse | look around |
| Mouse wheel | fly speed (zoom while following) |
| Left click | select a person |
| F | follow selected person |
| Tab | next person |
| Space, 1–8 | pause, speed (real time … max) |
| P / T / G / K / J / L | people, family tree, graph, knowledge, chronicle, name labels |
| C | fly home |
| H | help |

## Automatic builds on GitHub

Every push runs **Build**:

- **Check code** compiles all scripts and simulates 2 worlds for 15 years. It needs no license.
- **Build Windows EXE** builds the game with GameCI and publishes it under **Releases**.
  It needs three repository secrets (Settings → Secrets and variables → Actions):
  - `UNITY_EMAIL`: your Unity account email
  - `UNITY_PASSWORD`: your Unity account password
  - `UNITY_LICENSE`: the full text of your license file, after you have signed in to Unity Hub once on your PC.
    On Windows the file is `C:\ProgramData\Unity\Unity_lic.ulf`.

## Art credits (all CC0)

- Trees, rocks, plants, bark and leaf textures: [Poly Haven](https://polyhaven.com)
- Ground textures: [ambientCG](https://ambientcg.com)
- People, animations, animals, fish: [Quaternius](https://quaternius.com) (Universal Base Characters,
  Universal Animation Library, Ultimate Animated Animals, Animated Fish)

## Project layout

- `Assets/Evolution/Core`: the simulation in pure C#, with no engine code (world, people, brain, discovery, wildlife).
- `Assets/Evolution/Unity`: visuals, camera, observer UI and the AI-thought service.
- `Assets/Evolution/Resources`: shaders.
- `Assets/Evolution/Editor`: one-click build.
- `Tools/CoreTest`: headless runner. Example: `dotnet run --project Tools/CoreTest -c Release -- 4 100`
  runs 4 worlds for 100 years.
- `Tools/UnityCheck`: compiles the game scripts without Unity.

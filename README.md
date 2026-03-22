# Metaverse Project

Unity project for interactive 3D object inspection with a chat-style LLM assistant. The current prototype lets a user click objects in the scene, analyze their geometry, compare whether two objects fit inside each other, list scene objects, inspect material and physics properties, and generate a transparent wrapping box around a selected object.

## What This Project Does

The main experience lives in `Assets/Scenes/SampleScene.unity`.

In that scene, the project combines:

- A simple 3D environment with sample objects such as a `Cube`, `Capsule`, and `Plane`
- Mouse-based object selection
- Geometry analysis utilities for dimensions, surface area, volume, and bounds-based fit checks
- A chat UI built with TextMesh Pro
- An OpenRouter-backed LLM client that converts natural-language questions into structured intents and then turns computed results back into short natural replies

Example questions the current system is designed to handle:

- "What is the volume of this object?"
- "What are the dimensions?"
- "Does this fit inside a 2 x 3 x 4 box?"
- "Do these two selected objects fit inside each other?"
- "List all objects in the scene"
- "Give me complete info about this object"
- "Wrap this object in a box"

## Tech Stack

- Unity `2022.3.62f3`
- C#
- TextMesh Pro
- Unity UI (`uGUI`)
- Unity Visual Scripting package installed
- OpenRouter chat completions API

## Main Scene

- Open `Assets/Scenes/SampleScene.unity`
- The scene contains the core runtime setup:
  - `GameManager` with `LLMClient`
  - `Player` and `Main Camera` with `SimpleCameraController`
  - `ObjectSelector` for selecting up to two analyzable objects
  - Chat UI elements including `QueryInput`, `AskButton`, `ResponseText`, `ChatScrollView`, and `MessageTemplate`

Note: `ProjectSettings/EditorBuildSettings.asset` currently has no scenes added, so if you want to build the project you should add `SampleScene` to Build Settings first.

## How Interaction Works

### Object selection

- Single-click an object with `GeometryAnalyzer` to select it
- A first selected object is highlighted in yellow
- A second selected object is highlighted in cyan
- Double-click a selected object to deselect it

The most recently selected object is also used for single-object queries like volume, dimensions, and material/property inspection.

### Camera controls

- Mouse moves the camera look direction
- `W`, `A`, `S`, `D` move the player rig

### Chat flow

1. The user enters a prompt in the input field
2. `LLMClient` sends the prompt to OpenRouter
3. The LLM returns a JSON intent such as `volume`, `surface_area`, `fit`, `fit_selected`, `get_properties`, `get_complete_info`, or `wrap_in_box`
4. Local geometry code computes the answer in Unity
5. A second LLM call turns the computed result into a short natural-language response for the chat feed

## Project Structure

### Custom scripts

- `Assets/Scripts/LLMClient.cs`
  Handles chat submission, OpenRouter requests, intent parsing, and chat message rendering.

- `Assets/Scripts/GeometryAnalyzer.cs`
  Core geometry and object-analysis utility. Computes volume, surface area, dimensions, world bounds, material info, physical properties, full object reports, and transparent wrap-box generation.

- `Assets/Scripts/ObjectSelector.cs`
  Handles one-object and two-object selection, highlight colors, deselection, and fit visualization between two selected objects.

- `Assets/Scripts/SceneObjectLister.cs`
  Lists all active objects found in the current scene.

- `Assets/Scripts/SimpleCameraController.cs`
  Provides basic mouse-look and `WASD` movement.

- `Assets/Scripts/AutoScroll.cs`
  Keeps the chat scroll view pinned to the newest message.

- `Assets/Scripts/ObjectClickAnalyzer.cs`
  Older direct-click mesh info viewer. It appears to be separate from the newer LLM-driven interaction flow.

### Editor utility

- `Assets/Editor/MissingScriptFixer.cs`
  Adds a Unity editor menu item at `Tools/Metaverse/Fix GamaManager Missing Script` to remove missing scripts from `GameManager` or `GamaManager` objects and attach `LLMClient` if needed.

### Assets

- `Assets/Scenes/`
  Main playable scene.

- `Assets/Books/`
  Imported sample book assets and an example scene.

- `Assets/Tree.prefab` and `Assets/Tree_Textures/`
  Additional art assets used in the project.

## Setup

### Requirements

- Unity Hub
- Unity Editor `2022.3.62f3`
- Internet access for OpenRouter requests at runtime
- A valid OpenRouter API key

### Open the project

1. Open the folder in Unity Hub
2. Use Unity `2022.3.62f3`
3. Open `Assets/Scenes/SampleScene.unity`

### Configure the API key

There is a `.env` file template in the project root:

```env
OPENROUTER_API_KEY=your_openrouter_api_key_here
```

Important: the current runtime code does not automatically load `.env`. `LLMClient` uses its `apiKey` field from the Unity Inspector, so you should set the API key on the `LLMClient` component attached to `GameManager`.

For safety, avoid committing or sharing a scene with a real API key serialized into the Inspector. If a real key was used during local development, remove it from the scene and rotate the key before publishing the repository.

## Running the Prototype

1. Open `SampleScene`
2. Press Play
3. Click an analyzable object in the scene
4. Ask a geometry or scene question in the chat panel
5. For object-to-object fit checks, select two objects before asking

## Current Limitations

- Fit checks are bounds-based, not true mesh-packing or rotation-aware fitting
- The intent parser depends on LLM output being valid JSON
- `.env` exists as a template only and is not wired into runtime configuration
- Build Settings are not configured yet
- No automated tests are included in the repository

## Suggested Next Improvements

- Load the OpenRouter API key securely from environment variables or a local config file
- Add `SampleScene` to Build Settings
- Add clearer UI instructions for selection and controls
- Add validation and fallback handling for malformed LLM intent responses
- Separate prototype/demo assets from production scene assets

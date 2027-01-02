# Multiplayer FPS Shooter (Cross-Platform)

A cross-platform **1v1 to 4v4** multiplayer first-person shooter built with **Unity 6.3 LTS**, **C#**, **Netcode for GameObjects 2.x**, and **Unity Multiplayer Services Relay**. Players host or join matches via room codes across **WebGL**, **PC**, and **Android** with no manual port forwarding required.

- **Play in Browser (Unity Play):** https://play.unity.com/en/games/9f4a067f-11fa-4bb7-9a40-862e19bd1c62/fps-shooter
- **Unity Play Portfolio:** https://play.unity.com/en/user/c457f920-0acf-499d-8e8e-613bd985517a
- **Animation State Machine Testbed:** https://github.com/Neerajyadav-339/Animation-Test

> **WebGL tip:** Press `Esc` to unlock the mouse cursor inside the browser build.

---

## Screenshots

*Gameplay, lobby, and customizable Android HUD captures can be dragged directly into this section.*

---

## Key Features

### Multiplayer & Networking
- **Room-Code Matchmaking:** Host and join 1v1 to 4v4 sessions powered by **Unity Multiplayer Services Relay** with team switching and a **first-to-10 eliminations** win condition.
- **Authoritative State Sync:** Uses Netcode 2.x `NetworkVariable` and `NetworkList` for persistent match state (scores, rosters, health, held weapon IDs) and unified `[Rpc]` calls for firing, reloading, team swaps, and live kill feeds.
- **Loading Transitions:** Dedicated loading screen masks initial session startup and Relay join latency.

### Combat & Ballistics
- **Hybrid Aiming & Hit Detection:** Camera-center **raycast / SphereCast crosshair convergence** paired with **swept SphereCast projectiles** for rifles and SMGs to prevent high-velocity tunneling against kinematic networked players.
- **Shotgun & Throwables:** Physics-driven `Rigidbody` shotgun pellets alongside grenade mechanics.
- **Weapon Loop:** Proximity weapon pickups, weapon dropping, manual and auto-reload logic, random spawn weapon assignment, and loadout variety (**AK-9000**, **M4_8**, **Uzi**, and **Shotgun**).

### Movement, AI & Cross-Platform Controls
- **Tactical Stances:** Walk, sprint, jump, crouch (half speed), and prone (quarter speed, with movement locked while reloading prone). Character Animator state machines and prone transitions were prototyped and verified in [Animation-Test](https://github.com/Neerajyadav-339/Animation-Test) before integration.
- **AI Bots:** Support for AI bot opponents to test and populate matches.
- **Customizable Android Touch HUD:** Built-in HUD editor allowing mobile players to reposition, resize, and adjust opacity on touch buttons, plus sprint triggered by button or max joystick push.

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Engine & Language** | Unity 6.3 LTS, C# |
| **Networking** | Netcode for GameObjects 2.x (`NetworkVariable`, `NetworkList`, `[Rpc]`), Unity Multiplayer Services Relay |
| **Input & Physics** | Unity New Input System, Rigidbody Physics, Raycasting / Swept SphereCast |
| **Target Platforms** | WebGL (Unity Play), PC (Windows), Android |
| **Tooling** | Visual Studio, Git, GitHub |

---

## Running Locally

1. Clone the repository (auto-generated folders such as `Library/` are excluded via `.gitignore`):
   ```bash
   git clone [https://github.com/Neerajyadav-339/FPS.git](https://github.com/Neerajyadav-339/FPS.git)
   ```
2. Open the project folder in **Unity Hub** using **Unity 6.3 LTS** and let Unity restore packages and regenerate `Library/`.
3. Under **Edit → Project Settings → Services**, link your own **Unity Gaming Services (UGS)** Project ID and enable **Relay** in the Unity Cloud Dashboard so room-code hosting works.
4. Load the main menu/lobby scene and press **Play**, or build for **WebGL**, **Windows**, or **Android**.

---

## Engineering Ownership & Asset Attribution

- **Authored Code & Systems:** All C# gameplay scripts, Netcode 2.x synchronization architecture, Relay lobby/matchmaking flow, hybrid ballistics, Animator state-machine logic, AI bot integration, and HUD/UI systems were developed by **Neeraj Yadav**.
- **Third-Party Assets:** Selected 3D weapon models, character meshes, terrain/foliage, and environment props were sourced from free **Unity Asset Store** packs for rapid prototyping. All original asset credits remain with their respective creators on the Unity Asset Store.

---

## Author

**Neeraj Yadav** — Unity & C# Game Developer (Unity Junior Programmer Certified)
- LinkedIn: https://www.linkedin.com/in/neeraj-yadav-6854b1298/
- GitHub: https://github.com/Neerajyadav-339
- Email: yneeraj339@gmail.com

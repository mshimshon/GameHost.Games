## What is this?

A collection of CLI projects for installing and controlling game servers, one per supported game.

Each project standardizes an API for managing the full lifecycle of a game server: installation, configuration, MODs, and runtime control. Every CLI can run entirely standalone via regular console commands or bash scripts, designed with automation in mind and using [LunaticPanel](https://github.com/mshimshon/LunaticPanel) Core Libaries.

Servers are created under the `lgsm` user account, following a one-container-per-server policy — a single instance per container, you must not using multiple CLI on the same container and expect server to run smoothly you will most likely break apart.

Most CLIs wrap [SteamCMD](https://steam.com/) under the hood whenever it's available.

## Documentation
Full documentation will be provided soon (Commands, GameInfo, How to Setup Project and Implement the API).

## Recommendation
For the best experience, use [GameHost](https://gamehost.asylumfoundation.com), a purpose-built product that leverages these CLIs for seamless game server management.

## LICENSE
Every CLI is MIT licensed and will remain MIT forever, do whatever you need with it.


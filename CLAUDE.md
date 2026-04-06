## Sandbox Environment

This project uses a sandboxed Claude development container (`.cld/Dockerfile`).

**Runtimes:** .NET SDK 8.0, Godot 4.4 (Mono/C#), JDK 17 (for Android SDK)
**CLI tools:** Android SDK (platform-tools, build-tools 34.0.0, NDK 23.2), keytool (debug keystore generation)
**Host mounts:** `~/.nuget` (NuGet package cache)

# Unity — Version Reference

| Field | Value |
|-------|-------|
| **Engine Version** | Unity 2022.3 LTS |
| **Project Pinned** | 2026-06-11 |
| **LLM Knowledge Cutoff** | May 2025 |
| **Risk Level** | LOW — version is within LLM training data |

## Note

Unity 2022.3 LTS is within the LLM's training data. Engine reference docs are optional but can be added later if agents suggest incorrect APIs.

The exact patch version should be verified in Unity Hub. Unity 2022.3 LTS receives ongoing bug fix patches — use the latest available patch for stability.

## Key APIs for This Project

- **URP**: Universal Render Pipeline — post-processing, Volume profiles, custom render passes
- **Photon PUN2**: Multiplayer networking — room management, RPCs, state sync
- **Photon Voice 2**: Voice chat — proximity-based 3D audio
- **FMOD**: Dynamic audio — event-based sound design, terror director system
- **NavMesh**: AI pathfinding — entity navigation
- **Addressables**: Asset management — station modules, prefabs

## Known Considerations

- Unity 2022.3 uses .NET Standard 2.1 profile
- URP is the recommended pipeline for indie/mid-scope projects
- Photon PUN2 requires Unity 2018.4+ (compatible)
- FMOD requires separate Unity integration package

---

Run `/setup-engine refresh` to update this reference at any time.

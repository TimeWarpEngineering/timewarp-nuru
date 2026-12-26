# Work: repository review of timewarp-nuru

## Notes

- Review state and next action: `repo-review/state.md`
- Recommendations and questions for the owner: `repo-review/recommendations.md`

## Session

- 2026-12-23 inventory unit: claude-opus-5-6 / 7bf7f67e-ca4b-4dd1-b97a-05b0f7aa6af6
- 2026-12-23 boundary emit unit: claude-opus-5-6 / 3415c181-4615-40e4-a2d1-1e52cd444099
- 2026-12-23 boundary extract unit: claude-opus-5-6 / 9801e562-c3ca-4b91-adb3-159ef2d331af
- 2026-12-23 boundary core unit: claude-opus-5-6 / 341f7d8a-bffe-4c40-8121-2a2378b8c28e
- 2026-12-23 boundary hosts unit: claude-opus-5-6 / a3d9afd7-63a1-4497-96b4-1a1714d39caf
- 2026-12-23 boundary parsing unit: claude-opus-5-6 / 27ca2558-d281-42f3-a852-6e1c01c9559e
- 2026-12-23 boundary package unit: claude-opus-5-6 / f9483835-7f6e-4f0f-ad43-87e10699cfdf
- 2026-12-23 boundary repl unit: claude-opus-5-6 / e830792c-c7c9-48cc-aae0-6992d2e30d13
- 2026-12-23 boundary devcli unit: claude-opus-5-6 / 75cc3ba2-6c60-48be-a01c-49fa0b55edde
- 2026-12-23 boundary gen-model unit: claude-opus-5-6 / de48a2cc-a48c-48c3-bed9-d2992f7c8df4
- 2026-12-23 boundary ci-tool unit: claude-opus-5-6 / 41f4de84-51a9-4a5f-b8f6-bf6cc9c537c8
- 2026-12-23 boundary surface unit: claude-opus-5-6 / ab41abb4-9140-4270-81ab-72d171c9aaf4
- 2026-12-23 synthesis unit: claude-opus-5-6 / b6fb1e28-b71e-4054-8dbf-ddfd39f39fe4
- 2026-12-23 challenge round 1 partial (ranks 1-26): grok-4.7 / 01a2a327-6b15-7203-bea8-fdb789056208
- 2026-12-23 challenge round 1 (ranks 27-157): grok-4.7 / 01a2a33e-d9b0-7f83-b09f-f556a431647e
- 2026-12-26 drift pass 1 re-verification: claude-opus-5-6 / 2591b6ec-7e51-44a7-af66-86f1963d10f1
- 2026-12-26 drift pass 1 disposition: claude-opus-5-6 / 6fe40c1c-235b-4314-9c2b-e1385b857664
- 2026-12-26 disposition unit: claude-opus-5-6 / 18cde71e-24d3-4b2b-ad6e-ccf9cb4da12f
- 2026-12-26 recommendations unit: claude-opus-5-6 / fc74137b-4e82-493c-893e-f7f2703b4d29

## Owner questions

### Owner question

| Q1 | May `dev doctor --fix` keep writing the GitHub token to your `NuGet.Config` in clear text? The token has the `admin:org` scope, and on this machine gh itself keeps it in the keyring, not on disk. (RR-devcli-03) | No. Print the command instead, and let the person use a token with `read:packages` only | T72 |

Answer: No. `dev doctor --fix` stops writing the GitHub token. It prints the command, and the person uses a token with `read:packages` only. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q2 | Should `dev doctor` ask for the GitHub Packages feed only in repositories that declare it? Today it asks everywhere. (RR-devcli-04) | Yes. It also removes most of the need behind Q1 | T71, T72 |

Answer: Yes. `dev doctor` asks for the GitHub Packages feed only in repositories that declare it. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q3 | Should the AOT check in `dev doctor` accept `gcc` when `clang` is missing, and stop asking for the zlib headers? (RR-devcli-11) | No. No org machine without `clang` is known, so the finding can close with no change | T73 |

Answer: No. The AOT check keeps asking for `clang` and the zlib headers. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q4 | Should Ctrl+V in the REPL read the Wayland clipboard with `wl-paste` first, or should the system clipboard code be deleted, so that pasting is left to the terminal? On Wayland, Ctrl+V took 0.7 s and pasted one byte. (RR-repl-08) | Delete it. The clipboard is the only reason every Nuru app receives Amuru | T74, T75 |

Answer: The system clipboard code is deleted. Pasting is left to the terminal. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q5 | Should Nuru keep the session and command service lifetimes (`AddSessionScoped`, `AddCommandScoped`)? No org repository was found to use them. (RR-core-04) | Remove them. That also closes RR-emit-08 | T76 |

Answer: No. The session and command lifetimes are removed. (suggested answer, taken on Steven's request of 2026-12-26)

## Blocked

waiting on Steven: decisions recorded, ready to close

# Name the Nuru failures that slipped past current verification

## Description

Research only. Ask Nuru which real failures got past review and tests. Nuru already has a verify skill, `skills/tw-nuru-verify/` (task 523, PR #354). It already has Doctor and Evidence steps, which are the two patterns the eval borrowed from pstack's `create-verification-skill`. Extend that skill only where a failure that actually slipped through shows a real gap. Do not build a new verify skill.

This is Busara's revised verdict letter F (REWORK, med) from the samwise / pstack eval.

Source: [evaluations/2026-12-06-poteto-samwise-weeds-into-rules.md](https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-12-06-poteto-samwise-weeds-into-rules.md) in TimeWarpEngineering/timewarp-intel.

## Requirements

- Read `skills/tw-nuru-verify/SKILL.md` first.
- Ask Nuru (the repo specialist, or the project's own record) which real bugs or failures got past review and tests.
- Record those named failures in `## Results`. If none can be named, say so and change no skill.
- For each named failure, say whether `tw-nuru-verify` would have caught it. Amend `tw-nuru-verify` only for a failure it would have missed. Do not copy pstack code.
- Do not invent a full per-feature map or a periodic upkeep pass (eval options F's larger shape and G). Those wait until a real missed failure exists.

## Checklist

- [ ] Name the real Nuru failures that slipped past current verification, or record that none were found
- [ ] For each named failure, record whether `tw-nuru-verify` would have caught it
- [ ] Amend `tw-nuru-verify` only for a real gap; no new skill
- [ ] No skill change if no real slipped failure is named

## Consider Taratibu and Ramani

Consider whether a Ramani statechart could drive model-based verification for Nuru (exhaustive transitions, refusals, TraceCoverage) instead of, or in addition to, a prose verify skill. The eval parked formal checks (option H) behind CsCheck property-test work; this is only a research question, not a build in this task. Taratibu applies only if a later verify step belongs in a routine graph rather than a skill body.

## Session

- Created: 2026-12-06

## Notes

- Filed by Amina after Steven confirmed this specific task on 2026-12-06 ("ok file all of them").
- Steven also said on 2026-12-06 that Taratibu and Ramani can clarify and maybe should be considered in some of these tasks. See the section above.
- Groom 2026-12-08: rescoped from a new verify skill onto the existing `tw-nuru-verify` (task 523).

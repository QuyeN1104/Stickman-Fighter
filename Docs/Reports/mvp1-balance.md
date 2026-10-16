# MVP1 balance and locomotion fix

## Scope

This pass addresses unstable, sliding legs and loss of balance in the semi-physical stick fighter. The rig keeps physics-driven joints while locomotion supplies a deterministic support target. It now measures contact patches, balances around center of mass/support, solves a reachable hip-to-ankle leg pose, alternates swing legs, and plants a swinging leg when a combat skill takes control. Knee limits use the anatomical bend direction. Stance transitions receive extra root-height support while grounded.

The tuning remains in `CombatTuning.asset`; gameplay controls, combat resolution, and the scene builder retain their existing boundaries. No new package or build was added.

## Verification evidence

- Earlier EditMode run: 28/28 passed. It predates the final two walking tests/changes.
- A final 29-test Editor run was started, but Unity Editor was no longer reachable when its status was checked. Its result is unverified.
- Manual Editor physics probes on the updated rig: idle drift about 0.006 m over 60 simulated seconds; walking in both directions/facings retained support for 147–150 of 150 steps and lifted each foot about 0.08–0.13 m; maximum observed joint-anchor gap was below 0.018 m in the repeated mixed-action probe.
- Crouching after a jump lowered the root by about 0.21 m while remaining in Normal state. Ten mixed movement/crouch/kick cycles and stagger recovery did not cause an unintended fall in the manual probe.

These are prototype observations at a 1/60 s physics timestep, not device performance or human playtest results. Mobile/device validation and a confirmed final automated suite remain outstanding. No build was run, as requested.

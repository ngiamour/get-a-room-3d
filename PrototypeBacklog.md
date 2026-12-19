# Get A Room 3D — prototype follow-ups

Unity 6.7 URP, separate from the Phaser game. Values below are test defaults. Check off work after testing in Play Mode.

## Orders and kitchen
- [X] Step 10 — assign result in the weighted menu loop. Verify each dish with the other weight set to zero, then restore both. Check invalid menus and expired orders.
- [ ] Show order indicators and patience, take orders via Interact, list active tickets, handle cancellation and avoid duplicate payment.
- [ ] Compare one item per guest with multi-item tickets. Preserve quoted prices if the menu changes.
- [ ] Revisit $10 starting cash, ingredient costs, $5 sandwich, $3 lemonade, equal menu weights, 30/60 seconds patience and 12 seconds eating.
- [ ] Build reusable ingredient transformations, assembly and timed cooking. Track each batch separately. Test sandwich and lemonade first. Risotto is an example of a later multi-stage dish.
- [ ] Revisit fixed slots, carrying capacity, held-item clipping and throwing.

## Restaurant and customers
- [ ] Auto-register purchased and removed tables, validate seats, refresh navigation after layout changes.
- [ ] Test larger groups, seating choice, queues, shared departures, solo diners, friends and romantic pairs. Revisit 5-second spawn interval and 1.2-second spacing.
- [ ] Check overlap at entrance, seats and exit, player avoidance, and reservation cleanup after failed navigation.
- [ ] Replace capsule scaling and snapping with seated poses. Test hand holding, hugging and kissing across heights early. Try hiding awkward poses behind a menu.

## Gameplay and polish
- [ ] Test cooking, serving and romantic tension together in greybox. Tune visibility, layout effects, slipper deterrence, expulsion and unpaid orders.
- [ ] Balance grace periods, warnings, fines and forced closure. Check private-room capacity, occupancy, cleaning and fees if included.
- [ ] Migrate movement to rebindable Input Actions, save bindings, add a pause menu and tune movement acceleration and optional camera effects.
- [ ] Review HUD clutter, sound cues, character reactions and stylized URP materials after the core loop works.
- [ ] Test day reports, upgrades, persistence, three consecutive days and a Windows build with new players.
- [ ] Replace customer text indicators with icon bubbles, patience bars and expressive reactions.
- [ ] Introduce localization string tables for item names, interaction prompts and UI.
- [ ] Experiment with additional orders after customers finish eating.

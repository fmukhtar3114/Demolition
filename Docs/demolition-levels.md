# Demolition: 20 job designs

Every job brings in **one new idea** and shows it in the picture before any words are needed. Every job was checked with an automatic solver on the playable test: the physics gives the same result for the same plan, so each listed solution always works.

**Rules for every job**
- Win: every block ends up below the yellow target line.
- Fail: a big block hits anything marked PROTECT (house or car).
- A small knock on a protected object passes the job but costs 1 star ("SCRATCHED").
- Stars: 3 if you use the 3-star number of charges or fewer, 2 with one more charge, otherwise 1.
- Charges snap to the centre of the block you tap. Tap a charged block again to remove the charge.
- Steel blocks (dark blue, cross-braced) cannot take charges.
- Cracked blocks are weak spots: a charge there blasts harder.
- Rewarded ad: +1 charge, once per job.

## Act 1: Learn to blow things up (jobs 1–5)

| # | Name | New idea | Layout | Charges | 3★ with | Verified solution |
|---|---|---|---|---|---|---|
| 1 | First job | Tap, detonate, watch it fall | 6-floor concrete tower | 3 | 1 | Bottom-left leg |
| 2 | Low and wide | Wide buildings stand on many legs | 3-floor, 3 legs per floor | 3 | 2 | Bottom-left leg and 2nd-floor middle leg |
| 3 | Mind the house | Buildings fall toward the side you blow | 7-floor tower, house on the right | 3 | 1 | Bottom-left leg (away from the house) |
| 4 | Wood shop | Wood is light and falls easily | Two small wooden towers | 3 | 2 | Bottom-left leg of each tower |
| 5 | The chimney | Tall and thin falls like a tree | 11-block brick chimney, house on the right | 3 | 1 | 2nd block from the bottom |

## Act 2: Materials and shapes (jobs 6–10)

| # | Name | New idea | Layout | Charges | 3★ with | Verified solution |
|---|---|---|---|---|---|---|
| 6 | Old warehouse | Brick is heavy, wood is light | Wood tower and brick tower side by side | 3 | 2 | Bottom-left leg of each tower |
| 7 | Wide office | One leg holds it all up | 5-floor, 3 legs per floor | 3 | 1 | Bottom-left leg |
| 8 | Parking lot | Cars must be protected too | 6-floor tower, a car on each side | 3 | 2 | Bottom-left leg and 2nd-floor right leg |
| 9 | Wedding cake | A wide base holds a narrow top | 3 wide floors with 3 narrow floors on top | 3 | 1 | Bottom-left leg of the base |
| 10 | Water tower | Heavy weight on top helps you | Wooden legs, big water tank, house on the right | 2 | 1 | Bottom-left leg (away from the house) |

## Act 3: Tricky structures (jobs 11–15)

| # | Name | New idea | Layout | Charges | 3★ with | Verified solution |
|---|---|---|---|---|---|---|
| 11 | Skybridge | Joined towers fall together | Two 5-floor towers joined by a roof bridge | 3 | 2 | Bottom-left leg of each tower |
| 12 | Steel spine | Steel can't take charges | 6-floor, 3 legs, the middle legs are steel | 3 | 1 | 2nd-floor left leg |
| 13 | Chimney row | Dominoes | Three brick chimneys in a row | 3 | 1 | Middle chimney, 2nd block from the bottom |
| 14 | Tall and thin | Tall buildings need a plan | 9-floor narrow tower | 3 | 2 | Right legs on floors 2 and 3 |
| 15 | Tight squeeze | Drop it straight down | 8-floor tower, a house on each side | 4 | 2 | Right leg on floor 2 and left leg on floor 3 |

## Act 4: Put it all together (jobs 16–20)

| # | Name | New idea | Layout | Charges | 3★ with | Verified solution |
|---|---|---|---|---|---|---|
| 16 | Brick block | Many legs, few charges | 4-floor brick building, 4 legs per floor | 4 | 2 | Bottom legs 3 and 4 (counting from the left) |
| 17 | Glass giant | Some floors are steel | 8-floor tower, steel legs on floors 1 and 4 | 4 | 2 | Both legs on floor 3 |
| 18 | Neighbours | Protect two different things | 7-floor tower, house on the right, car on the left | 3 | 2 | Both bottom legs |
| 19 | Downtown | Three buildings, three materials | Brick, concrete and wood towers | 5 | 3 | Brick bottom-left leg, concrete bottom-right leg, concrete 2nd-floor left leg |
| 20 | Grand finale | Everything at once | Two towers with steel floors and a bridge, house on the right | 4 | 2 | Left tower 2nd-floor left leg and right tower bottom-left leg |

## Difficulty curve
- **Jobs 1–5:** most single charges near the bottom work. Players learn the controls and "it falls toward the side you blow".
- **Jobs 6–10:** fewer plans work, and players start looking for the key leg.
- **Jobs 11–15:** only 2–4 of the possible plans pass cleanly with the 3-star number of charges.
- **Jobs 16–20:** often only 1 or 2 plans give 3 stars. The finale passes in 8 of 66 two-charge plans, but only 2 are clean.

## Notes for the Unity version
- Keep the same-plan-same-result rule: fixed physics step, seeded randomness, charges snapped to block centres.
- Keep the auto-solver as an editor tool, so every new job is checked for a solution and its 3-star count.
- Jobs 21-35 (gas tanks, glass, wrecking ball) exist only in the Unity version: see `unity-status.md`.
- Ideas for later jobs: sideways-push charges, timed charges, stadiums.

# Tetris (Bringup) — kraineArcade

> **Not shipped.** "Tetris" is a trademark and its look is legally protected, so this practice game
> is excluded from builds. To run it locally, add `KARCADE_TETRIS` to **Project Settings → Player →
> Scripting Define Symbols** and add `Tetris.unity` to the build scene list. Do not commit either change.

Initial Tetris bringup for [issue #4](https://github.com/stkraine/kraineArcade/issues/4), aligned with the [Tetris Guideline](https://tetris.wiki/Tetris_Guideline) where practical.

## Implemented (core)
- **Playfield**: 10×20 visible + 20-row buffer (`TetrisBoard`)
- **Tetrominoes**: I, O, T, S, Z, J, L with standard spawn orientations and guideline color mapping
- **Super Rotation System (SRS)**: rotation states and kick tables for JLSTZ and I (`SRSKickData`)
- **7-bag randomizer**: shuffled bag of all 7 pieces (`SevenBagRandomizer`)
- **Spawn**: centered/left-rounded spawn in buffer rows
- **Hold**: single hold slot, one swap per lock (`TetrisGame.Hold`)
- **Preview**: next queue (6 pieces)
- **Ghost piece**: computed drop target (`TetrisBoard.GetGhostY`)
- **Lock delay**: 0.5s with move-reset behavior (max 15 resets)
- **Line clears** and collapse
- **Scoring**: basic guideline-style scoring (singles–tetris, soft/hard drop, combos, back-to-back, level from lines)
- **T-spin detection**: 3-corner rule (bringup); T-spin mini is a simplified approximation to refine
- **Game over**: spawn overlap / lock completely above visible playfield
- **Playable scene**: `Tetris.unity`, drawn at runtime by `TetrisView`, opened from the home screen
- **Screens**: pause, game over / play again, saved best score
- **Touch controls**: move, soft drop, hard drop, rotate both ways, hold

## Controls
| Action | Keyboard | Touch |
|---|---|---|
| Move | Left/Right or A/D | arrows (hold to repeat, or slide between them) |
| Soft drop | Down or S | down arrow |
| Hard drop | Space | DROP |
| Rotate clockwise / counter | Up or X / Z or Left Ctrl | curved arrows |
| Hold | C or Left Shift | HOLD |
| Pause / back | P or Escape | PAUSE |

The pause screen has two settings: **SYMBOLS** (a letter on every block) and **CALM** (reduced motion).

## Not yet implemented / follow-ups
- Audio and haptics (hook into `ArcadeFeedback.Cue`)
- IRS/IHS, configurable DAS/ARR/ARE, multiple lock-down modes
- Marathon/40 Lines/Ultra modes, level speed tables matching a specific guideline version exactly
- Multiplayer/garbage, swipe gestures, accessibility
- Testing on physical Android/iOS devices

## Tests
`Tests/EditMode/` (in this folder) covers the core rules (shapes, spawn, rotation, scoring, lock delay); `Tests/PlayMode/` drives the home screen to game over and back.

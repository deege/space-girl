# Arcade sounds

Click a file to hear or replace that cue. Keep its name and Unity .meta file when replacing it.
To synthesize just one sound, edit its notes, duration, pitch sweep or noise in
[the generator](../Tools/arcade_sounds.py) and run `python3 Tools/arcade_sounds.py Extend` with its filename stem.
With no argument the tool overwrites every listed WAV. Files are mono 44.1 kHz, 16-bit PCM.

| Trigger | WAV | Gain | Pitch |
| --- | --- | --- | --- |
| Groove ×2 | [Double.wav](../Assets/_Game/Audio/Resources/Arcade/Double.wav) | 0.65 | 1.0 |
| Groove ×3 | [Triple.wav](../Assets/_Game/Audio/Resources/Arcade/Triple.wav) | 0.65 | 1.0 |
| Groove ×5 | [MaxGroove.wav](../Assets/_Game/Audio/Resources/Arcade/MaxGroove.wav) | 0.65 | 1.0 |
| Lost streak | [GrooveBreak.wav](../Assets/_Game/Audio/Resources/Arcade/GrooveBreak.wav) | 0.65 | 1.0 |
| Extra heart | [Extend.wav](../Assets/_Game/Audio/Resources/Arcade/Extend.wav) | 0.65 | 1.0 |

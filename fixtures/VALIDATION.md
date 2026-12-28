# Verification summary

Production and pure checks compiled against unmodified official Meitou 0.53.0 assemblies using .NET SDK 11.0.100 (zero warnings/errors). 27 pure tests: eight flags, old identities, tide boundaries and menu window; 8 stock placement/cargo checks; five new coastal sites have dry and wet samples within 375 world units.

These checks do not start a graphical client, a game session, or load a real save. Do not equate compile or pure checks with actual game compatibility. No logs, game data, saved state or private paths are published.

Managed integration: 35 checks each in en_GB, fr_FR and de_DE (English fallback), against official 0.53 managed runtime and stock data, synthetic isolated saves. All eight real wreck sites recover uniquely, full inventory permits retry, tide timing and cancel work; SaveCapture/SaveLoader restore eight exhausted markers and cargo in native storage. No graphics, no real player save, no GPU; navigation path and actual UI clicks not tested.

2026-12-28: 0.2.1 regression test: native ModHost omitted the whole mod sidecar after its Write threw on malformed inner bytes. Preserve the exact bytes instead and disable markers and interactions; verified through native capture. 37 checks per EN/FR/DE fallback locale, 27 pure, 4 clean builds. Invalid outer envelope remains an engine-level limitation.

## 0.2.2 local Meitou 0.27
Exact installed managed runtime 0.27.0/API 2, production and test builds zero errors/warnings, 37/37 native managed checks each en_GB and fr_FR. Historical 0.53 build remains unchanged. No live gameplay, real saves, GUI or GPU.

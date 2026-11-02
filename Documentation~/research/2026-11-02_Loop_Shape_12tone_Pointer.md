# Loop shape (12tone, 2026): pointer

Research note. It does not define implemented behaviour.

- **Source:** 12tone, «I Listened To 500 Songs To Prove A Point» (YouTube, 2026-10-30, https://youtu.be/F7be6Aicdo0). It is a corpus study of chord loops in 500 Billboard year-end songs from 1976 to 2025.
- **Main note**, in Spanish, with the model, results and proposals: `D:\Projects\ALWTTT25\Docs\reference\ideas\2026-11-02_12tone_forma_de_bucles.md`.
- **Why it matters here:** it adds a second computable axis next to `Tools~/surprise/` (Cheung et al. 2019).
  - The **loop shape** has two parts:
    - **contour:** strong motion by fifth or step, weak motion by third or tritone;
    - **anchoring:** each chord is an island, connector, signpost or destination, depending on how it is entered and left.
  - The study could be replicated automatically on the McGill Billboard 2.0 corpus the tool already uses. The steps:
    1. detect loops;
    2. bucket them into 4 slots;
    3. label the functions;
    4. compare with his figures:
       - loop types: 71 % balanced, 22 % extreme, 7 % subdued;
       - destinations by position: 100 in position 1, 64 in 3, 48 in 4, 32 in 2.
- **Status:** a seed. A Music Lab critique of the model has been requested; its answer will be stored in `ALWTTT25/Docs/reference/taller-armonia/`. Nothing here touches the package before the ALWTTT demo.

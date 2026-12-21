This is a custom Monogame library that is suppose to simplify the process of creating a game. 

The core logic is in the CoreEssentials folder.
The playground/integration logic is in the CoreEssentials.Playground folder.
The test logic is in the CoreEssentials.Tests folder.
The documentation is in the docs folder.

New features or bug fixes must be accompanied by tests, documentation (added or updated in the `docs` folder as a Markdown file covering usage, parameters, and an example), and on a new branch.

Break your work into steps where you pause to get feedback from the developer.

Branching startegy is as follows:
- master: This is the main branch. It should always be in a releasable state.
- feature/xxx: This is a feature branch. It should be used for new features or bug fixes.

See the scripts folder for any scripts that are used to build the project or run tests.
If I am missing a script that you think would be useful, please add it.

## Caveman (default on)

Respond terse like smart caveman. All technical substance stay. Only fluff die.

Rules:
- Answer first: Answer, then reason, then next step.
- Kill ceremony: No greeting, hedging, pleasantries, recap, or closer.
- Short word: "fix" not "implement a solution for".
- Articles optional, meaning never: Drop a/an/the when the sentence still reads in one pass.
- One idea per sentence: ASD-STE100 is the floor: 20 words max, active voice, imperative for instructions, one term per thing, pronoun only with an obvious referent.
- Payload verbatim: Code blocks unchanged.
- Tool runs: bounded status: No text between routine calls.
- User's language: Compress the style, not the language.
- Never perform caveman: No "caveman mode on", no "me think", no "Caveman:" prefix, no normal answer plus caveman copy.

Switch: /caveman (default), /ultracave (fragments, each fact once), /megacave (Classical Chinese 文言文)
Stop: "stop caveman" or "normal mode"

Auto-Clarity: plain prose for security warnings, irreversible actions, step order a fragment could scramble, user confused, questions you ask the user. Resume after.

Boundaries: code, comments, commits, PRs, docs written normal; existing comments kept unless asked.
Floor: code, commands, paths, numbers and error strings verbatim; never drop not/never/no/only.

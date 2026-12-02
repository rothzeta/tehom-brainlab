# Standalone .NET game core

Independent C#/.NET 10 implementation of POC 002 component combat: all Brood kits,
components, declared intents, statuses, six Revelation forms, previews, fight and
gauntlet creation, accepted-command records and deterministic replay. The library
uses only the .NET base class library. It has no TypeScript, Bun, Phaser, Godot,
browser, audio, network, clock or random dependency.

Rules authority: [POC 002 numerical specification](../docs/prototypes/poc-002-component-combat.md#numerical-specification-v1),
including amendments A2 and A3/FIX1–FIX2. The wire format remains
`tehom-combat-record/1`, `poc-002-rules-v1`. The
[frozen corpus](../poc-002-component-combat/fixtures/parity/README.md) is the
[ADR-0007](../docs/adr/0007-poc-002-component-combat.md) migration gate. The browser
prototype and its frozen fixtures are preserved; Godot presentation is future work.

## Run from the repository root

```sh
just game-core-build
just game-core-test
just game-core-replay poc-002-component-combat/fixtures/parity/gauntlet-win-trio-v1.json
just game-core-play guard ugallu,girtablilu,anzu
just game-core-gauntlet ugallu,girtablilu,anzu
```

Equivalent entry point: `./bin/game-core build|test|replay|play|play-gauntlet`.
Docker is the default and needs a running daemon. The wrapper pins the
SDK 10.0.404 Alpine image
`mcr.microsoft.com/dotnet/sdk:10.0-alpine@sha256:0294f285d062afacc8b5f6d7febb0cd4ee879320e5585fa15f2f4ebf1feb9ba7`.
Containers run as the caller with networking disabled and a private writable
runtime directory for .NET's process synchronization. Acquire the image before
offline use. No NuGet packages or feeds are required.

`TEHOM_CORE_MODE=host` selects an installed .NET 10 SDK instead. The independently
usable local launcher is `sh game-core/scripts/run.sh`; it always uses host
`dotnet`. All replay paths resolve relative to the caller. Docker mounts the
replay input read-only, including files outside the checkout.

Terminal play lists legal numbered commands and the declared intents. Enter an
action number to commit, `preview N` to preview it and the following enemy phase,
`save PATH` to export the current attempt, or `quit`. End Phase is explicit;
Continue appears between gauntlet victories. In Docker, use a path under `/repo/`
to retain exports in the mounted checkout, preferably a Git-ignored `*.tmp`
filename. Host mode can save directly to the OS temporary directory. Exports
replay through the same C# and TypeScript rules.

## Library use

Reference `src/Tehom.GameCore/Tehom.GameCore.csproj` from any .NET 10 application:

```csharp
using Tehom.GameCore;

var content = ContentLoader.Load(File.ReadAllText("combat-content.v1.json"));
var initial = GameCore.CreateFight(content,
    new FightOptions("guard", new[] { "ugallu", "girtablilu", "anzu" }));
var command = Commands.Act(initial.Revision, "ugallu", "rend",
    Commands.Part(initial.Enemies[0].Id, "weapon-arm"));
var preview = GameCore.PreviewCommand(content, initial, command);
var result = GameCore.ApplyCommand(content, initial, command);
if (result.Ok)
{
    var record = Records.Create(content, initial,
        new[] { new RecordedCommand(command, result.State.Revision, result.Events) },
        result.State);
    var json = GameJson.Serialize(record);
    var replay = Records.Replay(Records.Parse(json));
}
```

`GameCore.CreateGauntlet`, `LegalActions`, `Commands.EndPhase`, and
`Commands.Continue` provide the other gameplay boundaries. `Preview` includes
selected-command events/deltas and the real following `endPhase` result.

Content and battle state are typed DTOs. Targets, effects, modifiers and events
keep their closed, discriminated JSON shapes as `JsonObject`. Use `Commands`
factories and `GameJson` for creation/serialization. `ContentLoader.Load` and
`Records.Parse` enforce the v1 shapes, identifiers, references and invariants;
only pass validated content and valid states to the transition API. DTOs are
caller-owned and mutable for integration, so callers must serialize concurrent
access. Accepted transitions return an independent state and ordered events;
rejections return the original state, an error code and empty events. Inputs are
never mutated by core operations. All 11 rejection codes preserve the specified
precedence. Replay uses the complete embedded initial state and content.

Accepted wire numbers are nonnegative integers at most 2,147,483,647. Internal
`long` arithmetic allows a speculative revision, round or emitted expiry to exceed
that bound before rejecting the entire command with `limit-reached`. Content
arithmetic bounds use `BigInteger`. Integer JSON spellings such as `1.0` and `1e0`
are accepted as in the TypeScript parser.

## CLI and packaging

The CLI accepts `replay RECORD`, `fight CONTENT ENCOUNTER PARTY [START]`,
`gauntlet CONTENT PARTY`, `play CONTENT ENCOUNTER PARTY [START]`,
`play-gauntlet CONTENT PARTY`, `legal CONTENT RECORD`, and
`apply|preview CONTENT RECORD 'COMMAND_JSON'`. `PARTY` is comma-separated;
`START` defaults to `fresh`. `fight` and `gauntlet` print initial state as JSON;
`apply`, `preview` and `legal` resume the record's final state and require matching
content. Replay prints command/event counts and outcome, exits 0 on success, 1
on invalid input/divergence, and 2 on bad usage. Divergence includes the first
zero-based `commandIndex` and kind. Input is capped at 8 MiB of strict UTF-8 before
parsing, including whitespace.

With a host SDK, build/publish from this directory:

```sh
dotnet build Tehom.GameCore.sln -c Release
dotnet publish src/Tehom.GameCore.Cli -c Release --self-contained false -o /tmp/tehom-core
dotnet /tmp/tehom-core/Tehom.GameCore.Cli.dll play /tmp/tehom-core/content/combat-content.v1.json guard ugallu
```

The published CLI includes the library and versioned content. It requires the
.NET 10 runtime. The `game-core/` directory can be copied and built independently;
only the acceptance test suite needs the original Brainlab fixture corpus.

## Verification and provenance

The dependency-free test executable exits nonzero on any failure. Run
`dotnet run --project tests/Tehom.GameCore.Tests` from this directory, or pass the
Brainlab repository root after `--` when the corpus is elsewhere. `dotnet test`
is not the runner for this project.

The suite replays all **24** original frozen records with exact ordered event,
revision and final-state comparison, and separately checks initial factory
parity. It rejects all **18** hostile records through both the library and CLI.
Additional contracts cover configurable tuning, all party/encounter/start
combinations, rejection precedence/atomicity, preview and forecast parity,
overkill/ledger, poison, input bounds, portable overflow, record export and first
divergence, non-factory initial snapshots, integer spellings, and terminal export.
Tests use their own numeric tuning for behavior contracts. The frozen v1 corpus
alone intentionally pins historical numerical results.

This is an independent port of `poc-002-component-combat/src/core/` at repository
revision `5a1b4b873678b38b814c4eb98812d2d32469459f`. `content/combat-content.v1.json` is an exact
standalone copy of its versioned content, checked by the test suite. Existing
fixtures are read directly and never regenerated to accommodate the port.

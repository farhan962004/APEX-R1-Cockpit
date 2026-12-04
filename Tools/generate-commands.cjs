// Regenerate the imported command table after editing ArtSource/commands.json.
const fs = require("node:fs");
const path = require("node:path");

const root = path.resolve(__dirname, "..");
const commands = JSON.parse(fs.readFileSync(path.join(root, "ArtSource/commands.json"), "utf8"));
const target = path.join(root, "Assets/R1/Runtime/Simulation/CockpitCommands.generated.cs");
const quote = value => JSON.stringify(String(value));

function value(expression) {
    return expression && typeof expression === "object" ? "Get(" + quote(expression.v) + ")" : quote(expression);
}

function condition(test) {
    if (test.op === "EQUALS") return value(test.a) + " == " + value(test.b);
    if (test.op !== "AND" && test.op !== "OR") throw Error("Unknown predicate " + test.op);
    return "(" + condition(test.a) + (test.op === "AND" ? " && " : " || ") + condition(test.b) + ")";
}

function statements(actions, indent) {
    const lines = [];
    for (const action of actions) {
        if (action.when) {
            lines.push(indent + "if (" + condition(action.when) + ")", indent + "{",
                ...statements(action.yes, indent + "    "), indent + "}");
            if (action.no.length) lines.push(indent + "else", indent + "{",
                ...statements(action.no, indent + "    "), indent + "}");
        } else if (action.retryInstrumentFeed) {
            lines.push(indent + "RetryInstrumentFeed();");
        } else if (action.go) {
            lines.push(indent + "Scene = " + quote(action.go) + ";");
        } else if ("key" in action) {
            lines.push(indent + "Set(" + quote(action.key) + ", " + value(action.value) + ");");
        } else if (!action.back) {
            throw Error("Unknown imported action " + JSON.stringify(action));
        }
    }
    return lines;
}

const lines = [
    "// Generated from ArtSource/commands.json by Tools/generate-commands.cjs.",
    "namespace Apex.R1", "{", "    public sealed partial class CockpitState", "    {",
    "        private void ApplyCommand(int command)", "        {", "            switch (command)", "            {",
    ...commands.map((_, index) => "                case " + index + ": Command" + index + "(); break;"),
    "            }", "        }"
];
commands.forEach((actions, index) => {
    if (index) lines.push("");
    lines.push("        private void Command" + index + "()", "        {", ...statements(actions, "            "), "        }");
});
lines.push("    }", "}", "");
const source = lines.join("\n");
if (process.argv.includes("--check")) {
    const current = fs.readFileSync(target, "utf8").replace(/\r\n/g, "\n");
    if (current !== source) { console.error("The generated command table is out of date."); process.exitCode = 1; }
} else {
    fs.writeFileSync(target, source);
}

using AiFactory.Modules.Orchestration.Pipeline;

namespace AiFactory.Modules.Orchestration.Tests;

public sealed class CodebaseStructureCheckTests : IDisposable
{
    private readonly string _root;

    public CodebaseStructureCheckTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "aif-check-" + Guid.NewGuid().ToString("n").Substring(0, 8));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* ignore */ }
    }

    [Fact]
    public void Empty_Output_Scores_Zero()
    {
        var r = CodebaseStructureCheck.Inspect(Array.Empty<string>(), _root);
        Assert.Equal(0, r.Score);
    }

    [Fact]
    public void Single_Bloated_Server_Js_Flags_Anti_Pattern()
    {
        var server = Write("server.js", new string('x', 8_000));
        var readme = Write("README.md", "# app\nrun: node server.js");
        var pkg = Write("package.json", "{ \"name\":\"x\", \"version\":\"0.0.0\" }");
        var gi = Write(".gitignore", "node_modules\n");

        var r = CodebaseStructureCheck.Inspect(new[] { server, readme, pkg, gi }, _root);

        Assert.True(r.Score < 80, $"expected score < 80, got {r.Score}");
        Assert.Contains(r.Issues, i => i.Contains("entrypoint is large", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(r.Issues, i => i.Contains("dominates", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Well_Structured_Backend_Phase_2_Passes_Without_Frontend()
    {
        var files = new[]
        {
            Write("README.md", "# app"),
            Write(".gitignore", "node_modules"),
            Write("backend/package.json", "{ \"name\":\"x\", \"scripts\":{\"dev\":\"ts-node src/index.ts\"} }"),
            Write("backend/src/index.ts", "import app from './app'; app.listen(3000);"),
            Write("backend/src/routes/users.ts", "export const usersRouter = () => {};"),
            Write("backend/src/controllers/users.ts", "export const list = () => {};"),
            Write("backend/src/services/users.ts", "export const fetch = async () => {};"),
            Write("backend/src/repositories/users.ts", "export const find = () => {};"),
            Write("backend/src/middleware/auth.ts", "export const auth = () => {};"),
            Write("backend/src/config/env.ts", "export const config = {};"),
            Write("backend/tests/users.test.ts", "test('ok', () => {});")
        };

        var r = CodebaseStructureCheck.Inspect(files, _root, phaseNumber: 2);

        Assert.True(r.Score >= 80, $"expected score >= 80, got {r.Score}; issues={string.Join('|', r.Issues)}");
    }

    [Fact]
    public void Backend_Files_At_Root_When_Frontend_Exists_Flag_Layout_Violation()
    {
        // Simulates the user's complaint: frontend/ exists but backend code is at the repo root.
        Write("README.md", "# app");
        Write(".gitignore", "node_modules");
        Write("package.json", "{ \"scripts\":{\"start\":\"node server.js\"} }");
        Write("src/server.js", "const express = require('express'); express().listen(3000);");
        Write("src/routes/users.js", "module.exports = () => {};");
        Write("frontend/package.json", "{ \"scripts\":{\"dev\":\"vite\"} }");
        Write("frontend/src/pages/Home.tsx", "export default () => <div/>;");

        var r = CodebaseStructureCheck.Inspect(AllFiles(), _root, phaseNumber: 3);

        Assert.Contains(r.Issues, i => i.Contains("backend code at the repo root", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Phantom_AtTypes_Helmet_Is_Flagged()
    {
        // The exact failure the user hit when running `npm i`.
        Write("README.md", "# app");
        Write("backend/package.json",
            "{\n" +
            "  \"name\":\"x\",\n" +
            "  \"scripts\": { \"dev\":\"ts-node src/index.ts\" },\n" +
            "  \"dependencies\": { \"express\":\"^4.19.0\", \"helmet\":\"^7.1.0\" },\n" +
            "  \"devDependencies\": { \"@types/helmet\":\"^6.0.0\", \"@types/express\":\"^4.17.21\" }\n" +
            "}");
        Write("backend/src/index.ts", "console.log('x');");

        var r = CodebaseStructureCheck.Inspect(AllFiles(), _root, phaseNumber: 2);

        Assert.Contains(r.Issues, i => i.Contains("phantom @types/helmet", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Package_Json_Without_Scripts_Is_Flagged()
    {
        Write("README.md", "# app");
        Write("backend/package.json", "{ \"name\":\"x\", \"dependencies\": {} }");
        Write("backend/src/index.ts", "x");

        var r = CodebaseStructureCheck.Inspect(AllFiles(), _root, phaseNumber: 2);

        Assert.Contains(r.Issues, i => i.Contains("scripts", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Phase_3_Without_Frontend_Flags_Missing_Frontend()
    {
        var files = new[]
        {
            Write("package.json", "{}"),
            Write("README.md", "x"),
            Write(".gitignore", ""),
            Write("src/index.ts", "const a = 1;"),
            Write("src/routes/r.ts", "a"),
            Write("src/services/s.ts", "a"),
            Write("tests/r.test.ts", "test('ok', () => {});")
        };

        var r = CodebaseStructureCheck.Inspect(files, _root, phaseNumber: 3);

        Assert.Contains(r.Issues, i => i.Contains("frontend", StringComparison.OrdinalIgnoreCase));
        Assert.True(r.Score < 80, $"expected phase-3 missing-frontend to score < 80, got {r.Score}");
    }

    [Fact]
    public void Unwired_Button_Flags_AntiPattern()
    {
        WriteBackend();
        Write("frontend/package.json", "{}");
        Write("frontend/src/pages/Home.tsx",
            "export default function Home(){\n" +
            "  return <button onClick={() => {}}>Click</button>;\n" +
            "}\n");

        var files = AllFiles();
        var r = CodebaseStructureCheck.Inspect(files, _root, phaseNumber: 4);

        Assert.Contains(r.Issues, i => i.Contains("unwired", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Buttons_Without_Loading_Or_Disabled_State_Flag()
    {
        WriteBackend();
        Write("frontend/package.json", "{}");
        Write("frontend/src/pages/Home.tsx",
            "import { api } from '../lib/api';\n" +
            "export default function Home(){\n" +
            "  return (<>\n" +
            "    <button onClick={() => api.list()}>One</button>\n" +
            "    <button onClick={() => api.list()}>Two</button>\n" +
            "    <button onClick={() => api.list()}>Three</button>\n" +
            "    <button onClick={() => api.list()}>Four</button>\n" +
            "  </>);\n" +
            "}\n");
        Write("frontend/src/lib/api/index.ts", "export const api = { list: async () => fetch('/api') };");

        var files = AllFiles();
        var r = CodebaseStructureCheck.Inspect(files, _root, phaseNumber: 4);

        Assert.Contains(r.Issues, i => i.Contains("state marker", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Frontend_With_Api_Client_And_States_Passes()
    {
        WriteBackend();
        Write("frontend/package.json", "{}");
        Write("frontend/src/lib/api/index.ts",
            "export const api = { list: async () => (await fetch('/api')).json() };");
        Write("frontend/src/pages/Home.tsx",
            "import { useMutation } from '@tanstack/react-query';\n" +
            "import { api } from '../lib/api';\n" +
            "export default function Home(){\n" +
            "  const m = useMutation({ mutationFn: api.list });\n" +
            "  return <button disabled={m.isPending} aria-busy={m.isPending} onClick={() => m.mutate()}>" +
            "{m.isPending ? 'Loading…' : 'Run'}</button>;\n" +
            "}\n");

        var files = AllFiles();
        var r = CodebaseStructureCheck.Inspect(files, _root, phaseNumber: 4);

        Assert.True(r.Score >= 80, $"expected phase-4 wired frontend to score >= 80, got {r.Score}; issues={string.Join('|', r.Issues)}");
        Assert.DoesNotContain(r.Issues, i => i.Contains("unwired", StringComparison.OrdinalIgnoreCase));
    }

    private void WriteBackend()
    {
        Write("README.md", "x");
        Write(".gitignore", "");
        Write("backend/package.json", "{\"scripts\":{\"dev\":\"ts-node src/index.ts\"}}");
        Write("backend/src/index.ts", "const a = 1;");
        Write("backend/src/routes/r.ts", "a");
        Write("backend/src/services/s.ts", "a");
        Write("backend/tests/r.test.ts", "test('ok', () => {});");
    }

    private string[] AllFiles() =>
        Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).ToArray();

    private string Write(string relative, string content)
    {
        var full = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }
}

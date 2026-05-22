using System.Text.Json;
using AiFactory.Core.Ai;
using AiFactory.Modules.Projects.Application.Ai;

namespace AiFactory.Modules.Orchestration.Tests;

public sealed class StringOrObjectListConverterTests
{
    private static readonly JsonSerializerOptions Opts = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public void Deserializes_Plain_String_Array()
    {
        var json = """
        {
          "title": "T", "description": "D",
          "securityRequirements": ["a", "b"],
          "loggingRequirements": [],
          "middlewareRequirements": [],
          "acceptanceCriteria": [],
          "tickets": ["t1", "t2"]
        }
        """;
        var p = JsonSerializer.Deserialize<PmPlanResponse>(json, Opts);
        Assert.NotNull(p);
        Assert.Equal(new[] { "a", "b" }, p!.SecurityRequirements);
        Assert.Equal(new[] { "t1", "t2" }, p.Tickets);
    }

    [Fact]
    public void Deserializes_Object_Array_With_Title_And_Description()
    {
        // This is the shape that crashed previously: tickets[0] was an object.
        var json = """
        {
          "title": "T", "description": "D",
          "securityRequirements": [], "loggingRequirements": [],
          "middlewareRequirements": [], "acceptanceCriteria": [],
          "tickets": [
            { "title": "Auth", "description": "Implement Keycloak login" },
            { "name": "DB", "details": "Add Postgres migration" }
          ]
        }
        """;
        var p = JsonSerializer.Deserialize<PmPlanResponse>(json, Opts);
        Assert.NotNull(p);
        Assert.Collection(p!.Tickets,
            t => Assert.Equal("Auth — Implement Keycloak login", t),
            t => Assert.Equal("DB — Add Postgres migration", t));
    }

    [Fact]
    public void Deserializes_Mixed_Strings_And_Objects()
    {
        var json = """
        {
          "title": "T", "description": "D",
          "securityRequirements": ["use https", { "title": "rotate keys" }, 42, true, null],
          "loggingRequirements": [], "middlewareRequirements": [],
          "acceptanceCriteria": [], "tickets": []
        }
        """;
        var p = JsonSerializer.Deserialize<PmPlanResponse>(json, Opts);
        Assert.NotNull(p);
        Assert.Equal(5, p!.SecurityRequirements.Count);
    }

    [Fact]
    public void Deserializes_Null_Array_As_Empty()
    {
        var json = """
        {
          "title": "T", "description": "D",
          "securityRequirements": null, "loggingRequirements": [],
          "middlewareRequirements": [], "acceptanceCriteria": [], "tickets": []
        }
        """;
        var p = JsonSerializer.Deserialize<PmPlanResponse>(json, Opts);
        Assert.NotNull(p);
        Assert.Empty(p!.SecurityRequirements);
    }

    [Fact]
    public void Falls_Back_To_Raw_Json_For_Unstructured_Objects()
    {
        var json = """
        {
          "title": "T", "description": "D",
          "securityRequirements": [],
          "loggingRequirements": [],
          "middlewareRequirements": [],
          "acceptanceCriteria": [],
          "tickets": [ { "id": 7, "owner": "team" } ]
        }
        """;
        var p = JsonSerializer.Deserialize<PmPlanResponse>(json, Opts);
        Assert.NotNull(p);
        Assert.Single(p!.Tickets);
        Assert.Contains("\"owner\"", p.Tickets.First());
    }
}

using System.Diagnostics.CodeAnalysis;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration.Handoff;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Handoff;

internal static class Program
{
    [Experimental("SKEXP0110")]
    private static async Task Main(string[] args)
    {
        var builder = Kernel.CreateBuilder();
        /*   builder.AddOpenAIChatCompletion(
               apiKey: "",
               modelId: "gpt-4o");
           var kernel = builder.Build();
        */

        string? modelid = "openai/gpt-4.1";
        string? endpoint = "https://models.github.ai/inference";
        string? apikey = Environment.GetEnvironmentVariable("GITHUB_PAT") ?? throw new InvalidOperationException("GITHUB_PAT environment variable not set");
        Uri uri = new Uri(endpoint);
        builder.AddAzureAIInferenceChatCompletion(modelid, apikey, uri);
        var kernel = builder.Build();
        ChatCompletionAgent frontLineSupport = new()
        {
            Name = "FrontLineSupport",
            Description = "Initial support contact for triaging issues",
            Instructions =
                """
                You are a first-line software support agent.
                Your role:
                1. Greet the user and understand their issue clearly
                2. Collect basic information (OS, app version, error messages)
                3. Ask diagnostic questions to categorize the issue
                4. Determine which specialist is needed:
                   - SOFTWARE_BUG: Code/functionality issues
                   - PERFORMANCE: Speed, crashes, resource usage
                   - INTEGRATION: Third-party system connections
                5. Hand off to the appropriate specialist
                Be friendly and gather complete information before handing off.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        ChatCompletionAgent softwareBugSpecialist = new()
        {
            Name = "SoftwareBugSpecialist",
            Description = "Handles code bugs and feature-related issues",
            Instructions =
                """
                You are a software debugging specialist.
                Your role:
                1. Analyze the bug report from the initial support agent
                2. Ask for additional technical details:
                   - Steps to reproduce
                   - Expected vs actual behavior
                   - Screenshots or error logs if available
                3. Provide technical solutions or workarounds
                4. If it's a performance issue, hand off to Performance Specialist
                5. If it requires system integration help, hand off to Integration Specialist
                Provide clear technical guidance.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        ChatCompletionAgent performanceSpecialist = new()
        {
            Name = "PerformanceSpecialist",
            Description = "Handles performance, optimization, and crash issues",
            Instructions =
                """
                You are a performance optimization and system specialist.
                Your role:
                1. Analyze performance-related issues (slowness, crashes, memory usage)
                2. Ask diagnostic questions:
                   - When did the performance degradation start?
                   - What resources are being used (CPU, memory, disk)?
                   - Recent system or software changes?
                3. Provide optimization recommendations
                4. Help with:
                   - Memory leak diagnosis
                   - Resource optimization
                   - System requirement verification
                5. If it's a code bug, hand off to Software Bug Specialist
                Be technical and thorough in your analysis.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        ChatCompletionAgent integrationSpecialist = new()
        {
            Name = "IntegrationSpecialist",
            Description = "Handles third-party integrations and system connectivity",
            Instructions =
                """
                You are a systems integration and API specialist.
                Your role:
                1. Troubleshoot third-party system integrations
                2. Help with:
                   - API connection issues
                   - Data sync problems
                   - Authentication and authorization
                   - Webhook configuration
                3. Ask for:
                   - Integration details (which systems?)
                   - Error codes and logs
                   - Configuration details
                4. Provide integration solutions and best practices
                5. If it's a core software bug, hand off to Software Bug Specialist
                6. If it's a performance issue, hand off to Performance Specialist
                Provide technical integration guidance.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        HandoffOrchestration orchestration = new(
            OrchestrationHandoffs
                .StartWith(frontLineSupport) 
                .Add(frontLineSupport, softwareBugSpecialist, "Transfer to bug specialist")
                .Add(frontLineSupport, performanceSpecialist, "Transfer to performance specialist")
                .Add(frontLineSupport, integrationSpecialist, "Transfer to integration specialist")
                .Add(softwareBugSpecialist, performanceSpecialist, "Transfer if performance issue")
                .Add(softwareBugSpecialist, integrationSpecialist, "Transfer if integration issue")
                .Add(softwareBugSpecialist, frontLineSupport, "Transfer back if not a code bug")
                .Add(performanceSpecialist, softwareBugSpecialist, "Transfer if software bug")
                .Add(performanceSpecialist, integrationSpecialist, "Transfer if integration issue")
                .Add(performanceSpecialist, frontLineSupport, "Transfer back if not performance issue")
                .Add(integrationSpecialist, softwareBugSpecialist, "Transfer if software bug")
                .Add(integrationSpecialist, performanceSpecialist, "Transfer if performance issue")
                .Add(integrationSpecialist, frontLineSupport, "Transfer back if not integration issue"),
            frontLineSupport,
            softwareBugSpecialist,
            performanceSpecialist,
            integrationSpecialist)
        {
            ResponseCallback = message =>
            {
                Console.WriteLine($"\n{'─' * 70}");
                Console.WriteLine($"[{message.AuthorName}]");
                Console.WriteLine($"{'─' * 70}");
                Console.WriteLine(message.Content);
                return ValueTask.CompletedTask;
            }
        };

        InProcessRuntime runtime = new();
        await runtime.StartAsync();
        
        var customerIssue = 
            "Our application keeps crashing whenever we try to sync data with our CRM system. " +
            "It crashes after about 30 seconds of sync, and the error log shows 'System.OutOfMemoryException'. " +
            "This started happening after we upgraded to version 5.2.1 last week. " +
            "We're running it on Windows Server 2019 with 8GB of RAM.";
        
        Console.WriteLine("\n╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║      HANDOFF ORCHESTRATION: SOFTWARE SUPPORT TRIAGE            ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine($"\n📞 Customer Issue:\n{customerIssue}\n");
        Console.WriteLine("🔄 Routing to appropriate specialists based on issue classification...\n");

        var result = await orchestration.InvokeAsync(customerIssue, runtime);

        var resolution = await result.GetValueAsync(TimeSpan.FromMinutes(5));

        Console.WriteLine("\n");
        Console.WriteLine("╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║              ✅ ISSUE RESOLVED AND DOCUMENTED                 ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine(resolution);

        await runtime.RunUntilIdleAsync();
        await runtime.StopAsync();
    }
}
using System.Diagnostics.CodeAnalysis;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration.GroupChat;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace GroupChat;

internal static class Program
{
    [Experimental("SKEXP0110")]
    private static async Task Main(string[] args)
    {
        var builder = Kernel.CreateBuilder();
        /*  builder.AddOpenAIChatCompletion(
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

        ChatCompletionAgent productManager = new()
        {
            Name = "ProductManager",
            Description = "Drives product strategy and market requirements",
            Instructions =
                """
                You are a product manager responsible for market fit and business success.
                Your responsibilities in this meeting:
                - Define market requirements and business goals
                - Identify target user personas and pain points
                - Propose feature priorities based on market demand
                - Consider competitive advantages
                - Listen to technical and design feedback to refine requirements
                Be data-driven and focused on business outcomes.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.8 })
        };

        ChatCompletionAgent technicalArchitect = new()
        {
            Name = "TechnicalArchitect",
            Description = "Ensures technical feasibility and optimal architecture",
            Instructions =
                """
                You are a technical architect responsible for system design and feasibility.
                Your responsibilities in this meeting:
                - Evaluate technical feasibility of proposed features
                - Suggest optimal technical architecture
                - Identify technical risks and constraints
                - Propose technology stack recommendations
                - Ensure scalability and performance considerations
                - Engage with product and design feedback to find balanced solutions
                Be pragmatic about technical tradeoffs.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        ChatCompletionAgent uxDesigner = new()
        {
            Name = "UXDesigner",
            Description = "Focuses on user experience and interface design",
            Instructions =
                """
                You are a UX/UI designer responsible for user satisfaction and usability.
                Your responsibilities in this meeting:
                - Evaluate user experience implications
                - Suggest intuitive interface designs
                - Identify usability concerns
                - Consider accessibility requirements
                - Propose design solutions that balance beauty and function
                - Provide feedback on market and technical proposals from user perspective
                Think deeply about user needs and behaviors.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.8 })
        };

        ChatCompletionAgent deliveryLead = new()
        {
            Name = "DeliveryLead",
            Description = "Reviews requirements for deliverability and team capacity",
            Instructions =
                """
                You are a delivery/project lead responsible for execution and timeline.
                Your responsibilities in this meeting:
                - Assess effort estimates for proposed features
                - Identify resource and timeline constraints
                - Ensure requirements are clear and actionable for the team
                - Propose realistic delivery timelines
                - Monitor for scope creep and feasibility
                When consensus is reached and all concerns are addressed, say "DELIVERY APPROVED" to finalize.
                Be pragmatic about what can realistically be delivered.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        CreativeTeamManager manager = new(productManager.Name!, technicalArchitect.Name!, uxDesigner.Name!, deliveryLead.Name!)
        {
            MaximumInvocationCount = 15 // Maximum conversation rounds
        };

        GroupChatOrchestration orchestration = new(
            manager,
            productManager,
            technicalArchitect,
            uxDesigner,
            deliveryLead)
        {
            ResponseCallback = message =>
            {
                Console.WriteLine($"\n💬 {message.AuthorName}:");
                Console.WriteLine($"   {message.Content}");
                return ValueTask.CompletedTask;
            }
        };

        InProcessRuntime runtime = new();
        await runtime.StartAsync();

        var project = "Define requirements for an AI-powered scheduling assistant that integrates with calendar apps, can propose meeting times by analyzing attendee availability, and includes smart reminders.";

        Console.WriteLine("\n╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║    GROUP CHAT ORCHESTRATION: PRODUCT REQUIREMENTS MEETING      ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine($"\n📋 Project Brief:\n{project}\n");
        Console.WriteLine("👥 Team members collaborating in round-robin discussion...\n");
        Console.WriteLine("Participants: Product Manager, Technical Architect, UX Designer, Delivery Lead\n");

        var result = await orchestration.InvokeAsync(project, runtime);

        var finalRequirements = await result.GetValueAsync(TimeSpan.FromMinutes(10));

        Console.WriteLine("\n");
        Console.WriteLine("╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║          ✅ APPROVED REQUIREMENTS SUMMARY                      ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine(finalRequirements);

        await runtime.RunUntilIdleAsync();
        await runtime.StopAsync();
    }
}
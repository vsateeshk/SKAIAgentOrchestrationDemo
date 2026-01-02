using System.Diagnostics.CodeAnalysis;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration.Concurrent;
using Microsoft.SemanticKernel.Agents.Orchestration.Transforms;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Concurrent;

internal static class Program
{
    [Experimental("SKEXP0110")]
    static async Task Main(string[] args)
    {
        var builder = Kernel.CreateBuilder();
        string? modelid = "openai/gpt-4.1";
        string? endpoint = "https://models.github.ai/inference";
        string? apikey = Environment.GetEnvironmentVariable("GITHUB_PAT") ?? throw new InvalidOperationException("GITHUB_PAT environment variable not set");
        Uri uri = new Uri(endpoint);
        builder.AddAzureAIInferenceChatCompletion(modelid, apikey, uri);
        var kernel = builder.Build();

        // Market Analysis Agent - Analyzes target market and competition
        ChatCompletionAgent marketAnalyst = new()
        {
            Name = "MarketAnalyst",
            Description = "Analyzes market trends, competitor landscape, and target demographics",
            Instructions =
                """
                You are a market research expert.
                For the given product launch, analyze:
                - Target market size and demographics
                - Key competitors and their strengths/weaknesses
                - Market gaps and opportunities
                - Price positioning strategy
                - Current market trends in this space
                Provide actionable market insights in 5-7 bullet points.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        // Technical Specs Agent - Evaluates technical features and advantages
        ChatCompletionAgent technicalExpert = new()
        {
            Name = "TechnicalExpert",
            Description = "Evaluates technical specifications and innovation advantages",
            Instructions =
                """
                You are a technology and product engineering expert.
                For the given product, analyze:
                - Key technical specifications and innovations
                - Hardware and software advantages over competitors
                - Performance benchmarks and capabilities
                - Technology roadmap relevance
                - Technical barriers to entry for competitors
                Highlight unique technical selling points in 5-7 bullet points.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        // Marketing Strategy Agent - Develops go-to-market strategy
        ChatCompletionAgent marketingStrategist = new()
        {
            Name = "MarketingStrategist",
            Description = "Creates marketing and brand positioning strategies",
            Instructions =
                """
                You are a marketing strategist and brand expert.
                For the product launch, develop:
                - Brand positioning and messaging
                - Key marketing channels and tactics
                - Influencer and partnership opportunities
                - Launch timing and promotional campaigns
                - Social media and digital marketing approach
                Provide actionable marketing recommendations in 5-7 bullet points.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        // Financial Analyst Agent - Projects financials and ROI
        ChatCompletionAgent financialAnalyst = new()
        {
            Name = "FinancialAnalyst",
            Description = "Projects financials, pricing strategy, and return on investment",
            Instructions =
                """
                You are a financial analyst and business strategist.
                For the product launch, analyze:
                - Revenue projections and profit margins
                - Pricing strategy justification
                - Break-even analysis
                - Marketing and launch budget allocation
                - Expected ROI and payback period
                Provide financial insights and recommendations in 5-7 bullet points.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();
        StructuredOutputTransform<ProductLaunchAnalysis> outputTransform =
            new(chatCompletionService,
                new OpenAIPromptExecutionSettings { ResponseFormat = typeof(ProductLaunchAnalysis) });

        ConcurrentOrchestration<string, ProductLaunchAnalysis> orchestration = new(
            marketAnalyst,
            technicalExpert,
            marketingStrategist,
            financialAnalyst)
        {
            ResultTransform = outputTransform.TransformAsync,
            ResponseCallback = message =>
            {
                Console.WriteLine($"  ✓ {message.AuthorName} analysis completed!");
                return ValueTask.CompletedTask;
            }
        };

        InProcessRuntime runtime = new();
        await runtime.StartAsync();

        Console.WriteLine("\n");
        Console.WriteLine("╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║     CONCURRENT ORCHESTRATION: PRODUCT LAUNCH ANALYSIS          ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine($"\nAnalyzing new smartphone: Galaxy S25 Pro\n");
        Console.WriteLine("🚀 4 expert teams analyzing in PARALLEL...\n");

        var result = await orchestration.InvokeAsync(
            "Provide comprehensive analysis for launching the Galaxy S25 Pro smartphone in the market",
            runtime);

        var analysis = await result.GetValueAsync(TimeSpan.FromSeconds(90));

        Console.WriteLine("\n✅ Analysis Complete!\n");

        await runtime.RunUntilIdleAsync();
        await runtime.StopAsync();
    }

    private sealed class ProductLaunchAnalysis
    {
        public List<string> MarketInsights { get; set; } = [];
        public List<string> TechnicalAdvantages { get; set; } = [];
        public List<string> MarketingStrategy { get; set; } = [];
        public List<string> FinancialProjections { get; set; } = [];
    }
}
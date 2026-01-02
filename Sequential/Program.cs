using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration.Sequential;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Sequential;

internal static class Program
{
    [Experimental("SKEXP0110")]
    private static async Task Main(string[] args)
    {
        var builder = Kernel.CreateBuilder();

        /*
        builder.AddOpenAIChatCompletion(
            apiKey: Environment.GetEnvironmentVariable("GITHUB_PAT") ?? throw new InvalidOperationException("GITHUB_PAT environment variable not set"),
            modelId: "openai/gpt-4.1");
        */
        string? modelid = "openai/gpt-4.1";
        string? endpoint = "https://models.github.ai/inference";
        string? apikey = Environment.GetEnvironmentVariable("GITHUB_PAT") ?? throw new InvalidOperationException("GITHUB_PAT environment variable not set");
        Uri uri = new Uri(endpoint);
        builder.AddAzureAIInferenceChatCompletion(modelid, apikey, uri);
        var kernel = builder.Build();

        ChatCompletionAgent contractAnalyzer = new()
        {
            Name = "ContractAnalyzer",
            Description = "Analyzes contracts for key terms, obligations, and potential risks",
            Instructions =
                """
                You are a contract analysis specialist.
                Given a contract scenario, provide:
                - Key parties and their obligations
                - Important dates and deadlines
                - Payment terms and conditions
                - Termination clauses
                - Identified risks and concerns
                Be thorough and methodical in your analysis.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };
        
        ChatCompletionAgent complianceOfficer = new()
        {
            Name = "ComplianceOfficer",
            Description = "Reviews contracts for legal compliance and regulatory requirements",
            Instructions =
                """
                You are a compliance and regulatory expert.
                Based on the contract analysis, review for:
                - Compliance with relevant laws and regulations
                - Data protection and privacy requirements (GDPR, CCPA, etc.)
                - Industry-specific compliance needs
                - Insurance and liability coverage requirements
                - Recommended compliance checks and documentation
                Provide clear compliance recommendations.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        ChatCompletionAgent riskAssessmentSpecialist = new()
        {
            Name = "RiskAssessmentSpecialist",
            Description = "Creates risk assessment and mitigation strategies for contracts",
            Instructions =
                """
                You are a risk management and mitigation specialist.
                Based on the contract analysis and compliance review, create:
                - Risk assessment matrix (high/medium/low impact)
                - Identified vulnerabilities and gaps
                - Specific mitigation strategies for each risk
                - Recommended contract amendments or additions
                - Action plan with priorities
                Provide a comprehensive risk management plan ready for stakeholder review.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        SequentialOrchestration orchestration = new(
            contractAnalyzer,
            complianceOfficer,
            riskAssessmentSpecialist)
        {

            ResponseCallback = message =>
            {
                Console.WriteLine($"\n{'═'} {message.AuthorName} {'═'}");
                Console.WriteLine(message.Content);
                Console.WriteLine();
                return ValueTask.CompletedTask;
            }
        };

        InProcessRuntime runtime = new();
        await runtime.StartAsync();

        var userInput = "We need to review and assess risks for a B2B SaaS service agreement with a major enterprise customer. The contract includes 3-year commitment, monthly payments of $50,000, and includes data processing of customer information.";

        Console.WriteLine("╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║   SEQUENTIAL ORCHESTRATION: LEGAL CONTRACT REVIEW PIPELINE     ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine($"\nContract Scenario:\n{userInput}\n");
        Console.WriteLine("Processing through 3 agents in sequence...\n");
        Console.WriteLine("Step 1: Contract Analysis");
        Console.WriteLine("  ↓");
        Console.WriteLine("Step 2: Compliance Review");
        Console.WriteLine("  ↓");
        Console.WriteLine("Step 3: Risk Assessment & Mitigation Plan\n");

        var result = await orchestration.InvokeAsync(userInput, runtime);

        var riskManagementPlan = await result.GetValueAsync(TimeSpan.FromMinutes(2));

        Console.WriteLine("\n");
        Console.WriteLine("╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║          FINAL RISK MANAGEMENT PLAN (READY FOR REVIEW)        ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine(riskManagementPlan);

        await runtime.RunUntilIdleAsync();
        await runtime.StopAsync();
    }
}
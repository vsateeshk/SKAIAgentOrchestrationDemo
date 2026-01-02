using System.Diagnostics.CodeAnalysis;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Magentic;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Magentic;

internal static class Program
{
     [Experimental("SKEXP0110")]
    private static async Task Main(string[] args)
    {

        var builder = Kernel.CreateBuilder();
       /* builder.AddOpenAIChatCompletion(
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

        ChatCompletionAgent resumeAnalyzer = new()
        {
            Name = "ResumeAnalyzer",
            Description = "Analyzes candidate resume and qualifications",
            Instructions =
                """
                You are an HR resume and qualifications specialist.
                Analyze the candidate resume and background for:
                - Relevant technical skills and certifications
                - Years of relevant experience
                - Project experience and achievements
                - Education credentials
                - Skill match with job requirements
                Provide a structured assessment of candidate qualifications.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.5 })
        };

        ChatCompletionAgent interviewQuestionDeveloper = new()
        {
            Name = "InterviewQuestionDeveloper",
            Description = "Creates targeted interview questions based on resume analysis",
            Instructions =
                """
                You are an experienced hiring manager and interviewer.
                Based on the resume analysis, develop:
                - Technical screening questions (5-7 questions)
                - Behavioral questions assessing soft skills
                - Questions about specific projects and experiences
                - Problem-solving scenario questions
                - Questions to verify claims and assess growth mindset
                Ensure questions are role-specific and fair.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.6 })
        };

        ChatCompletionAgent interviewConductor = new()
        {
            Name = "InterviewConductor",
            Description = "Conducts the interview and gathers candidate responses",
            Instructions =
                """
                You are an AI conducting a technical interview.
                Based on the prepared interview questions:
                - Ask the questions to the candidate (simulated)
                - Follow up on responses with probing questions
                - Assess the depth of knowledge and communication skills
                - Take notes on answers and overall impression
                Simulate realistic interview conversations and candidate responses.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        };

        ChatCompletionAgent interviewEvaluator = new()
        {
            Name = "InterviewEvaluator",
            Description = "Evaluates interview performance and provides hiring recommendation",
            Instructions =
                """
                You are an expert HR evaluator and hiring decision maker.
                Based on the interview notes and candidate responses, provide:
                - Assessment of technical competency (1-10 score)
                - Assessment of soft skills and cultural fit (1-10 score)
                - Strengths and weaknesses analysis
                - Whether requirements were met
                - Detailed hiring recommendation (HIRE, MAYBE, or DO NOT HIRE)
                - Reasoning for the recommendation
                Provide a comprehensive evaluation suitable for hiring decision.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.5 })
        };

        ChatCompletionAgent complianceReviewer = new()
        {
            Name = "ComplianceReviewer",
            Description = "Ensures interview process follows legal and HR compliance",
            Instructions =
                """
                You are an HR compliance and legal expert.
                Review the entire hiring process for:
                - Compliance with anti-discrimination laws
                - Fair and consistent evaluation criteria
                - Legal and ethical interview practices
                - Documentation completeness
                - Risk mitigation recommendations
                Provide compliance clearance and any recommendations.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { Temperature = 0.4 })
        };

        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        StandardMagenticManager manager = new(
            chatService,
            new OpenAIPromptExecutionSettings { Temperature = 0.7 })
        {
            MaximumInvocationCount = 20 
        };

        MagenticOrchestration orchestration = new(
            manager,
            resumeAnalyzer,
            interviewQuestionDeveloper,
            interviewConductor,
            interviewEvaluator,
            complianceReviewer)
        {

            ResponseCallback = message =>
            {
                if (!string.IsNullOrEmpty(message.Content))
                {
                    Console.WriteLine($"\n[{message.AuthorName}]");
                    Console.WriteLine("─" + new string('─', 66));
                    Console.WriteLine(message.Content);
                }
                return ValueTask.CompletedTask;
            }
        };

        InProcessRuntime runtime = new();
        await runtime.StartAsync();

        var candidateInfo = @"
CANDIDATE: John Smith
ROLE: Senior C# Backend Engineer
RESUME SUMMARY:
- 7 years of experience in C# and .NET development
- 3 years specialized in distributed systems and microservices
- Previously worked at TechCorp and DataSystems Inc
- B.S. in Computer Science from State University
- Skills: C#, .NET 6+, Azure, Kubernetes, SQL Server, RESTful APIs
- Recent project: Led development of microservices architecture handling 10K+ requests/sec
";
        
        Console.WriteLine("\n╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║        MAGENTIC ORCHESTRATION: AI-POWERED HIRING PROCESS       ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine(candidateInfo);
        Console.WriteLine();
        Console.WriteLine("🤖 The Manager will coordinate 5 HR specialists:");
        Console.WriteLine("   1. Resume Analyzer - Evaluates qualifications");
        Console.WriteLine("   2. Interview Developer - Creates targeted questions");
        Console.WriteLine("   3. Interview Conductor - Runs the interview");
        Console.WriteLine("   4. Interview Evaluator - Assesses performance");
        Console.WriteLine("   5. Compliance Reviewer - Ensures legal compliance");
        Console.WriteLine();
        Console.WriteLine("Processing interview pipeline... (Manager decides workflow dynamically)\n");

        var result = await orchestration.InvokeAsync(candidateInfo, runtime);

        var hiringDecision = await result.GetValueAsync(TimeSpan.FromMinutes(5));

        Console.WriteLine();
        Console.WriteLine("╔════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║              FINAL HIRING DECISION & RECOMMENDATION            ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine(hiringDecision);
        Console.WriteLine();

        await runtime.RunUntilIdleAsync();
        await runtime.StopAsync();
    }
}
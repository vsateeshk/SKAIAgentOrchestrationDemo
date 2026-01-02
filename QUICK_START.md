# Quick Start Guide - AI Agent Orchestration

Get up and running with the AI Agent Orchestration samples in 5 minutes!

---

## ⚡ 5-Minute Setup

### 1. Clone & Open
```bash
# Clone the repository
git clone https://github.com/yourusername/AIAgentOrchestration-main.git
cd AIAgentOrchestration-main

# Open in Visual Studio or VS Code
code .
# or
start AIAgentOrchestrationDemo.sln
```

### 2. Configure API Key
Edit each `Program.cs` file and update:
```csharp
string? apikey = "YOUR_GITHUB_MODELS_KEY_HERE";
// or use Azure OpenAI
// string? apikey = "YOUR_AZURE_KEY_HERE";
```

Get API keys from:
- **GitHub Models**: https://github.com/models
- **Azure OpenAI**: https://azure.microsoft.com/en-us/products/ai-services/openai-service/

### 3. Build Solution
```bash
dotnet build AIAgentOrchestrationDemo.sln
```

### 4. Run Examples
```bash
# Concurrent - Parallel Processing
dotnet run --project Concurrent/Concurrent.csproj

# Sequential - Pipeline Processing
dotnet run --project Sequential/Sequential.csproj

# Handoff - Intelligent Routing
dotnet run --project Handoff/Handoff.csproj

# GroupChat - Consensus Building
dotnet run --project GroupChat/GroupChat.csproj

# Magentic - Dynamic Orchestration
dotnet run --project Magentic/Magentic.csproj
```

---

## 🎯 Understanding Each Pattern (2 Minutes Each)

### Pattern 1: CONCURRENT
**What**: Multiple agents work in **parallel** on independent tasks
**When**: Analyzing something from multiple perspectives
**Example**: Product launch analysis from market, technical, marketing, and financial angles
```
Task → [Agent A] ┐
      [Agent B] ├→ Aggregated Results
      [Agent C] ┤
      [Agent D] ┘
```

### Pattern 2: SEQUENTIAL
**What**: Agents work in **sequence** - each builds on previous output
**When**: Step-by-step transformation or refinement
**Example**: Contract analysis → Compliance review → Risk assessment
```
Input → [Agent A] → [Agent B] → [Agent C] → Final Result
```

### Pattern 3: HANDOFF
**What**: **Smart routing** between agents based on issue type
**When**: Different issues need different specialists
**Example**: Support ticket → Route to bug/performance/integration specialist
```
Issue → [Classifier] → Routes to → [Specialist A/B/C] → Resolution
```

### Pattern 4: GROUP CHAT
**What**: Multiple agents **discuss** in round-robin to reach consensus
**When**: Complex decisions need multiple stakeholder perspectives
**Example**: Requirements meeting with Product, Technical, Design, Delivery leads
```
[Agent A] ↔
[Agent B] ↔ [Manager] → Consensus Decision
[Agent C] ↔
[Agent D] ↔
```

### Pattern 5: MAGENTIC
**What**: **Manager-driven** dynamic orchestration of agents
**When**: Complex workflows with non-obvious sequencing
**Example**: Hiring process - resume → questions → interview → evaluation → compliance
```
Input → [Manager] → Decides → [Agent Selection] → [Next Agent] → Final Result
```

---

## 📝 Customization (5 Minutes)

### Change Agent Instructions
```csharp
ChatCompletionAgent myAgent = new()
{
    Name = "MyAgent",
    Instructions = """
        You are...
        Your job is to...
        Focus on...
        Output should be...
        """,
    Kernel = kernel,
    Arguments = new KernelArguments(
        new OpenAIPromptExecutionSettings { Temperature = 0.7 })
};
```

### Change Temperature
- **0.3** = Deterministic (best for analysis, logic)
- **0.5** = Balanced (good default)
- **0.7** = Creative (good for generation)
- **0.9** = Very creative (for brainstorming)

### Change Input/Scenario
```csharp
// In any Program.cs, change the input:
var input = "Your custom scenario here...";

var result = await orchestration.InvokeAsync(input, runtime);
```

---

## 🔍 Debugging Tips

### See What's Happening
Add detailed logging:
```csharp
ResponseCallback = message =>
{
    Console.WriteLine($"Agent: {message.AuthorName}");
    Console.WriteLine($"Timestamp: {DateTime.Now}");
    Console.WriteLine($"Message: {message.Content}");
    Console.WriteLine("---");
    return ValueTask.CompletedTask;
}
```

### Check API Connection
```csharp
// Test if kernel is working
var test = await kernel.InvokeAsync<string>(
    "SimplePlugin", 
    "SimpleFunction", 
    new KernelArguments { ["input"] = "test" });
Console.WriteLine($"API Working: {!string.IsNullOrEmpty(test)}");
```

### Increase Timeout
```csharp
// If getting timeout errors, increase wait time
var result = await orchestration.InvokeAsync(input, runtime);
var output = await result.GetValueAsync(TimeSpan.FromMinutes(10)); // Increased from 2
```

---

## 🚀 Next Steps

### Level 1: Explorer
- ✅ Run all 5 examples
- ✅ Read the README
- ✅ Change the input text
- ✅ Adjust temperature values

### Level 2: Implementer
- ✅ Modify agent instructions
- ✅ Create agents for your domain
- ✅ Test different scenarios
- ✅ Measure performance

### Level 3: Builder
- ✅ Create custom orchestrators
- ✅ Combine patterns
- ✅ Build production systems
- ✅ Integrate with your apps

---

## 📚 Code Examples

### Example 1: Simple Custom Scenario
```csharp
// Create a custom agent
ChatCompletionAgent translator = new()
{
    Name = "Translator",
    Description = "Translates text to Spanish",
    Instructions = "Translate the following to Spanish, only output the translation",
    Kernel = kernel,
    Arguments = new KernelArguments(
        new OpenAIPromptExecutionSettings { Temperature = 0.3 })
};

// Use with Sequential pattern
SequentialOrchestration orchestration = new(translator, /* ... */);
var result = await orchestration.InvokeAsync("Hello, how are you?", runtime);
```

### Example 2: Custom Response Logging
```csharp
ResponseCallback = message =>
{
    var timestamp = DateTime.Now.ToString("HH:mm:ss");
    var content = message.Content?.Length > 100 
        ? message.Content.Substring(0, 100) + "..." 
        : message.Content;
    
    Console.WriteLine($"[{timestamp}] {message.AuthorName}: {content}");
    return ValueTask.CompletedTask;
}
```

### Example 3: Timeout Handling
```csharp
try
{
    var result = await orchestration.InvokeAsync(input, runtime);
    var output = await result.GetValueAsync(TimeSpan.FromMinutes(5));
    Console.WriteLine("Success!");
}
catch (TimeoutException)
{
    Console.WriteLine("Operation timed out - increase timeout or simplify input");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}
```

---

## ⚙️ Common Issues & Fixes

| Issue | Solution |
|-------|----------|
| **API Key Invalid** | Check key format, verify in GitHub/Azure console |
| **Timeout Error** | Increase TimeSpan value, simplify input |
| **Low Quality Output** | Improve agent instructions, lower temperature |
| **Agent Won't Handoff** | Check handoff rules in orchestration config |
| **Build Failed** | Run `dotnet restore`, check .NET version (9.0+) |
| **Permission Denied** | Check file permissions, run as admin if needed |

---

## 📊 Performance Tips

### Faster Execution
```csharp
// Lower temperature = faster + more deterministic
new OpenAIPromptExecutionSettings { Temperature = 0.3 }

// Shorter instructions = faster processing
Instructions = "Be concise. Output key points only."
```

### Better Results
```csharp
// Higher temperature = more creative but slower
new OpenAIPromptExecutionSettings { Temperature = 0.8 }

// More detailed instructions = better quality
Instructions = "You are an expert... Consider... Focus on..."
```

### Parallel Faster
```csharp
// Concurrent pattern is fastest for independent tasks
ConcurrentOrchestration<string, Result> orchestration = 
    new(agent1, agent2, agent3, agent4);
// All 4 run in parallel!
```

---

## 🎓 Learning Path

```
Day 1: Understand Patterns (1-2 hours)
  └─ Read README.md
  └─ Study architecture diagrams
  └─ Review code comments

Day 2: Run Examples (2-3 hours)
  └─ Run Concurrent example
  └─ Run Sequential example
  └─ Run Handoff example
  └─ Run GroupChat example
  └─ Run Magentic example

Day 3: Customize (2-3 hours)
  └─ Modify agent instructions
  └─ Change input scenarios
  └─ Experiment with temperatures
  └─ Test different inputs

Day 4: Build (3-4 hours)
  └─ Design custom agents
  └─ Choose orchestration pattern
  └─ Implement for your domain
  └─ Test with real data

Day 5: Optimize (2-3 hours)
  └─ Performance tuning
  └─ Error handling
  └─ Documentation
  └─ Deployment prep
```

---

## 💡 Ideas to Try

### 1. Email Classification
Use Handoff pattern to route emails to:
- Spam Filter → Spam Folder
- Sales Classifier → Sales Team
- Support Classifier → Support Team

### 2. Document Review
Use Sequential pattern:
- Extract key info → Check compliance → Create summary

### 3. Code Review
Use GroupChat pattern:
- Developer + Tech Lead + Security Expert discuss code

### 4. Content Creation
Use Magentic pattern:
- Research → Strategy → Write → Edit → SEO → Publish

### 5. Customer Service
Use Handoff pattern:
- Triage → Route to specialist → Resolve

---

## 📞 Quick Help

**Q: Where do I get an API key?**
A: https://github.com/models (free tier available)

**Q: Can I use Azure OpenAI instead?**
A: Yes, change the builder method in Program.cs

**Q: How do I add a 6th agent?**
A: Add new ChatCompletionAgent, include in orchestration constructor

**Q: Can I save results to a file?**
A: Yes, add `File.WriteAllText("results.txt", output);`

**Q: How do I debug what agents are saying?**
A: Use ResponseCallback to log each message

---

## 🎬 Getting Started Video Script

1. Clone repo (30 seconds)
2. Open in VS Code (30 seconds)
3. Update API key (1 minute)
4. Run Concurrent example (2 minutes)
5. Understand output (2 minutes)
6. Modify instructions (2 minutes)
7. Run again with changes (2 minutes)

**Total: ~10 minutes to first working example**

---

## 📦 What's Included

✅ 5 complete, working examples
✅ Well-commented source code
✅ Comprehensive README
✅ This quick start guide
✅ Change summary document
✅ .NET 9.0 project files
✅ NuGet package references

---

## 🚀 Ready to Go!

1. **Clone the repo**
2. **Add API key**
3. **Run an example**
4. **See it work!**

That's it! Start with Concurrent, then explore the others.

Happy coding! 🎉

---

**Need Help?** Check the README.md for detailed documentation.

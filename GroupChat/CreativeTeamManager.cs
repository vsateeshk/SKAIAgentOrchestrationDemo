using System.Diagnostics.CodeAnalysis;
using Microsoft.SemanticKernel.Agents.Orchestration.GroupChat;
using Microsoft.SemanticKernel.ChatCompletion;

// ReSharper disable ConvertToPrimaryConstructor

namespace GroupChat;

[Experimental("SKEXP0110")]
internal sealed class CreativeTeamManager : RoundRobinGroupChatManager
{
    private readonly string _productManagerName;
    private readonly string _technicalArchitectName;
    private readonly string _uxDesignerName;
    private readonly string _deliveryLeadName;

    public CreativeTeamManager(string productManagerName, string technicalArchitectName, string uxDesignerName, string deliveryLeadName)
    {
        _productManagerName = productManagerName;
        _technicalArchitectName = technicalArchitectName;
        _uxDesignerName = uxDesignerName;
        _deliveryLeadName = deliveryLeadName;
    }

    public override async ValueTask<GroupChatManagerResult<bool>> ShouldTerminate(
        ChatHistory history,
        CancellationToken cancellationToken = default)
    {
        // Checks if MaximumInvocationCount has been reached.
        var result = await base.ShouldTerminate(history, cancellationToken);

        if (!result.Value)
        {
            var lastMessage = history.LastOrDefault();
            if (lastMessage?.AuthorName == _deliveryLeadName &&
                lastMessage.Content?.Contains("DELIVERY APPROVED", StringComparison.OrdinalIgnoreCase) == true)
            {
                result = new GroupChatManagerResult<bool>(true)
                {
                    Reason = "Delivery Lead approved the requirements"
                };
            }
        }

        return result;
    }

    [Experimental("SKEXP0110")]
    public override ValueTask<GroupChatManagerResult<string>> FilterResults(
        ChatHistory history,
        CancellationToken cancellationToken = default)
    {
        // Gather all perspectives from the meeting
        var productInput = history
            .Reverse()
            .FirstOrDefault(m => m.AuthorName == _productManagerName)?.Content ?? "";

        var technicalInput = history
            .Reverse()
            .FirstOrDefault(m => m.AuthorName == _technicalArchitectName)?.Content ?? "";

        var designInput = history
            .Reverse()
            .FirstOrDefault(m => m.AuthorName == _uxDesignerName)?.Content ?? "";

        var deliveryInput = history
            .Reverse()
            .FirstOrDefault(m => m.AuthorName == _deliveryLeadName)?.Content ?? "";

        var finalSummary = $@"
═══════════════════════════════════════════════════════════════
APPROVED REQUIREMENTS SUMMARY
═══════════════════════════════════════════════════════════════

📊 PRODUCT REQUIREMENTS (from {_productManagerName}):
{productInput}

⚙️  TECHNICAL ARCHITECTURE (from {_technicalArchitectName}):
{technicalInput}

🎨 USER EXPERIENCE DESIGN (from {_uxDesignerName}):
{designInput}

📅 DELIVERY TIMELINE & FEASIBILITY (from {_deliveryLeadName}):
{deliveryInput}

═══════════════════════════════════════════════════════════════
STATUS: ✅ APPROVED AND READY FOR DEVELOPMENT
═══════════════════════════════════════════════════════════════
";

        return ValueTask.FromResult(
            new GroupChatManagerResult<string>(finalSummary)
            {
                Reason = "Final approved requirements from cross-functional team"
            });
    }
}
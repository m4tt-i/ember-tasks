using System.Text.Json.Serialization;
using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Crafting;
using Kiln;

namespace EmberTasks.Kiln.Networking;

/// <summary>Carries requests about shared recipes and the bases that can count for them to a server, and the answers back.</summary>
/// <remarks>Every reply contains the complete list. Messages arrive in order, so the latest reply is always the newest.</remarks>
internal sealed class SharedRecipeNetwork(SharedRecipeService service, BaseStockReader stock) : IDisposable
{
    /// <summary>The largest message. The longest possible list of shared recipes must fit.</summary>
    public const int MaximumMessageBytes = 65_536;

    private const string ChannelName = "ember-tasks:shared-recipes";
    private const string ProtocolVersion = "1";

    private NetChannel? channel;

    /// <summary>Gets or sets what receives the server's replies on a client.</summary>
    public Action<SharedRecipeReply>? Received { get; set; }

    /// <summary>Gets or sets what receives the list of bases on a client.</summary>
    public Action<BaseListReply>? BasesReceived { get; set; }

    /// <summary>Registers the optional channel. Players and servers without it keep working.</summary>
    public void Register()
    {
        if (channel is not null || !Capabilities.Is("kiln.net") || !Network.Available)
        {
            return;
        }

        channel = Network.Channel(ChannelName, ProtocolVersion, required: false, maxMessageBytes: MaximumMessageBytes)
            .RegisterJson(EmberTasksNetworkJsonContext.Default.SharedRecipeRequest, HandleRequest, NetDirection.ToServer)
            .RegisterJson(EmberTasksNetworkJsonContext.Default.SharedRecipeReply, HandleReply, NetDirection.ToClient)
            .RegisterJson(EmberTasksNetworkJsonContext.Default.BaseListRequest, HandleBaseRequest, NetDirection.ToServer)
            .RegisterJson(EmberTasksNetworkJsonContext.Default.BaseListReply, HandleBaseReply, NetDirection.ToClient);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        channel?.Dispose();
        channel = null;
        Received = null;
        BasesReceived = null;
    }

    /// <summary>Sends a request, unless the server does not offer shared recipes.</summary>
    public bool TrySend(SharedRecipeRequest request) => channel?.ReachesServer == true && channel.SendToServer(request);

    /// <summary>Asks for the bases, unless the server does not offer them.</summary>
    public bool TryRequestBases() => channel?.ReachesServer == true && channel.SendToServer(new BaseListRequest());

    private void HandleBaseRequest(BaseListRequest request, NetContext context)
    {
        if (context.Player != EntityId.None)
        {
            context.Reply(stock.ListBases(context.Player, isHost: false));
        }
    }

    private void HandleBaseReply(BaseListReply reply, NetContext context)
    {
        if (context.Sender.IsServer && reply.Bases is not null && reply.Bases.All(item => item?.AltarIds is not null))
        {
            BasesReceived?.Invoke(reply);
        }
    }

    private void HandleRequest(SharedRecipeRequest request, NetContext context)
    {
        if (context.Player != EntityId.None)
        {
            context.Reply(service.Handle(context.Player, request, isHost: false));
        }
    }

    private void HandleReply(SharedRecipeReply reply, NetContext context)
    {
        if (context.Sender.IsServer
            && reply.Recipes is not null
            && reply.Recipes.All(recipe => recipe?.Materials is { } materials && materials.All(material => material is not null)
                && recipe.BaseIds is not null))
        {
            Received?.Invoke(reply);
        }
    }
}

/// <summary>Names what a player wants to do with shared recipes.</summary>
internal enum SharedRecipeAction
{
    /// <summary>Only asks for the current list.</summary>
    List,

    /// <summary>Shares a recipe for the chosen bases, or for the one the player stands in.</summary>
    Share,

    /// <summary>Changes the number of crafts by a difference.</summary>
    ChangeCrafts,

    /// <summary>Ticks a recipe off.</summary>
    Complete,

    /// <summary>Opens a completed recipe again.</summary>
    Reopen,

    /// <summary>Removes a recipe for everyone.</summary>
    Remove,

    /// <summary>Changes the bases whose chests count.</summary>
    SetBases
}

/// <summary>Contains an untrusted request of a player.</summary>
/// <param name="Action">What to do.</param>
/// <param name="Id">The shared recipe to change.</param>
/// <param name="RecipeId">The game's recipe to share.</param>
/// <param name="Crafts">The number of crafts to share, or the difference to apply.</param>
/// <param name="BaseIds">The bases whose chests should count.</param>
internal sealed record SharedRecipeRequest(
    SharedRecipeAction Action,
    Guid Id = default,
    uint RecipeId = 0,
    int Crafts = 0,
    Guid[]? BaseIds = null);

/// <summary>Contains the shared recipes and what the receiving player may do with them.</summary>
/// <param name="IsAvailable">Whether the player may see shared recipes here.</param>
/// <param name="CanShare">Whether the player may share recipes.</param>
/// <param name="CanComplete">Whether the player may tick recipes off.</param>
/// <param name="Message">Why the request was refused, in the player's language, or null.</param>
/// <param name="Recipes">All shared recipes.</param>
internal sealed record SharedRecipeReply(bool IsAvailable, bool CanShare, bool CanComplete, string? Message, SharedRecipeEntry[] Recipes)
{
    /// <summary>Gets the reply for a player who may not see shared recipes.</summary>
    public static SharedRecipeReply Unavailable { get; } = new(false, false, false, null, []);
}

/// <summary>Contains one shared recipe as seen by one player.</summary>
/// <param name="Id">The identifier of the shared entry.</param>
/// <param name="RecipeId">The game's recipe.</param>
/// <param name="Crafts">How often it should be crafted.</param>
/// <param name="IsCompleted">Whether it was ticked off.</param>
/// <param name="CanChange">Whether this player may change the number of crafts and remove it.</param>
/// <param name="Materials">The ingredients.</param>
/// <param name="BaseIds">The bases whose chests count.</param>
internal sealed record SharedRecipeEntry(
    Guid Id,
    uint RecipeId,
    int Crafts,
    bool IsCompleted,
    bool CanChange,
    SharedRecipeMaterial[] Materials,
    Guid[] BaseIds);

/// <summary>Contains one ingredient of a shared recipe.</summary>
/// <remarks>The short names keep the longest possible list within one message.</remarks>
/// <param name="ItemId">The item that names the ingredient, or 0 when it is unknown.</param>
/// <param name="Amount">How many units one craft needs.</param>
/// <param name="AcceptsSimilar">Whether the game accepts similar items too.</param>
/// <param name="Available">The units in the chests of the base, or null when they are not counted for this player.</param>
internal sealed record SharedRecipeMaterial(
    [property: JsonPropertyName("i")] uint ItemId,
    [property: JsonPropertyName("n")] int Amount,
    [property: JsonPropertyName("s")] bool AcceptsSimilar,
    [property: JsonPropertyName("a")] int? Available)
{
    /// <summary>Converts the ingredient, so that it is named and drawn like one of a noted recipe.</summary>
    public RecipeMaterial ToRecipeMaterial() => new(Amount, ItemId == 0 ? [] : [new MaterialOption(ItemId)], AcceptsSimilar);

    /// <summary>Compares the ingredient with what all crafts need.</summary>
    public MaterialNeed GetNeed(int crafts) => new(Available, Amount * crafts);
}

/// <summary>Asks for the bases whose chests can count.</summary>
internal sealed record BaseListRequest;

/// <summary>Contains the bases of the world for a player who may choose between them.</summary>
/// <param name="CanChoose">Whether the player may choose bases here.</param>
/// <param name="Bases">All bases.</param>
internal sealed record BaseListReply(bool CanChoose, BaseEntry[] Bases)
{
    /// <summary>Gets the reply for a player who may not choose bases.</summary>
    public static BaseListReply Unavailable { get; } = new(false, []);
}

/// <summary>Contains one base.</summary>
/// <param name="Id">Its current identifier.</param>
/// <param name="AltarIds">The identifiers of all its flame altars. One of them may have been its identifier before.</param>
/// <param name="Name">The name a player gave its flame altar, or null.</param>
/// <param name="IsCurrent">Whether the asking player stands in it.</param>
internal sealed record BaseEntry(Guid Id, Guid[] AltarIds, string? Name, bool IsCurrent);

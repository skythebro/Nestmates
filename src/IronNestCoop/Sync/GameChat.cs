using IronNestCoop.Core;
using IronNestCoop.Net.Session;
using IronNestCoop.Net.Wire;
using IronNestCoop.UI;

namespace IronNestCoop.Sync;

public sealed class GameChat : SyncModule
{
    public override string Name => "gamechat";
    
    public static GameChat Instance { get; private set; }

    public void SendMessage(string msg)
    {
        if (!Coop.InSession)
            return;

        NetWriter writer = Coop.Writer();
        writer.Str(msg);
        
        Coop.Send(Msg.Chat, writer);
    }

    public GameChat() => Instance = this;

    public override void Register(Session s) => s.On((ushort)Msg.Chat, OnEvent);

    private void OnEvent(in MsgContext ctx, NetReader body)
    {
        Player player = Coop.Session.GetPlayer(ctx.FromSlot);
        if (player == null)
            return;
        
        Toasts.Add($"{player.Name}: {body.Str()}", Theme.PlayerColor(PlayerInfo.Decode(player.Info).Color));
    }
}
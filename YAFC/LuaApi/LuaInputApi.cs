using MoonSharp.Interpreter;
using YAFC.Input;
using YAFC.LuaApi.Extensions;

namespace YAFC.LuaApi
{
    public sealed class LuaInputApi : ILuaApi
    {
        private readonly Script _script;
        private readonly IInput _input;

        public LuaInputApi(LuaApiContext ctx)
        {
            _script = ctx.Script;
            _input = ctx.Input;
        }

        public void Register()
        {
            _script.Globals.Set("btn", DynValue.NewCallback(btn));
            _script.Globals.Set("btnp", DynValue.NewCallback(btnp));
            _script.Globals.Set("btnr", DynValue.NewCallback(btnr));
            _script.Globals.Set("players", DynValue.NewCallback(players));
            _script.Globals.Set("local_player", DynValue.NewCallback(local_player));
        }

        private DynValue btn(ScriptExecutionContext ctx, CallbackArguments args)
        {
            int btnId = LuaApiExtensions.IntArg(args, 0, "btn");
            int player = PlayerArg(args, 1, "btn");
            return DynValue.NewBoolean(_input.IsDown(player, btnId));
        }

        private DynValue btnp(ScriptExecutionContext ctx, CallbackArguments args)
        {
            int btnId = LuaApiExtensions.IntArg(args, 0, "btnp");
            int player = PlayerArg(args, 1, "btnp");
            return DynValue.NewBoolean(_input.IsPressed(player, btnId));
        }

        private DynValue btnr(ScriptExecutionContext ctx, CallbackArguments args)
        {
            int btnId = LuaApiExtensions.IntArg(args, 0, "btnr");
            int player = PlayerArg(args, 1, "btnr");
            return DynValue.NewBoolean(_input.IsReleased(player, btnId));
        }

        private DynValue players(ScriptExecutionContext ctx, CallbackArguments args) => DynValue.NewNumber(_input.PlayerCount);
        private DynValue local_player(ScriptExecutionContext ctx, CallbackArguments args) => DynValue.NewNumber(_input.LocalPlayer);

        private static int PlayerArg(CallbackArguments args, int index, string func)
        {
            DynValue? v = args.RawGet(index, false);
            return v == null || v.IsNil() ? 0 : LuaApiExtensions.IntArg(args, index, func);
        }
    }
}

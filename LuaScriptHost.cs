using System;
using System.Collections.Generic;
using MoonSharp.Interpreter;

namespace DingoLuaScripting
{
    public sealed class LuaScriptHost
    {
        private readonly Script _script;
        private readonly Dictionary<string, DynValue> _runFnCache = new();

        public LuaScriptHost(Action<string> log = null, CoreModules modules = CoreModules.Preset_Default)
        {
            if (log != null)
                Script.DefaultOptions.DebugPrint = log;

            _script = new Script(modules);
        }

        public void RegisterApiType<T>() => UserData.RegisterType(typeof(T));
        public void RegisterApiType(Type t) => UserData.RegisterType(t);

        public DynValue GetOrCompileRunFunction(string scriptId, string luaCode)
        {
            if (_runFnCache.TryGetValue(scriptId, out var fn))
                return fn;

            var res = _script.DoString(luaCode);

            if (res.Type != DataType.Function)
                throw new ScriptRuntimeException($"Script '{scriptId}' must return a function(ctx). Got: {res.Type}");

            _runFnCache[scriptId] = res;
            return res;
        }

        public DynValue StartCoroutine(DynValue runFunction, Table ctx)
        {
            var co = _script.CreateCoroutine(runFunction);
            co.Coroutine.Resume(ctx);
            return co;
        }

        public void Resume(DynValue coroutine)
        {
            var co = coroutine.Coroutine;
            if (co.State == CoroutineState.Dead)
                return;
            co.Resume();
        }

        public Table NewContext() => new(_script);
    }
}
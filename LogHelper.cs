using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using MethodDecorator.Fody.Interfaces;
using Serilog;
using Serilog.Events;
namespace MyLog
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor)]
    public class MethodLoggerAttribute : Attribute, IMethodDecorator
    {
        [MethodDecorator]
        public MethodLoggerAttribute()
        {
        }
        private MethodBase _method;
        private object[] _arguments;
        private static readonly SerilogLoggerService _logger = LogHelper.GetAopLogger();

        string argStr;
        public void Init(object instance, MethodBase method, object[] args)
        {
            _method = method;
            _arguments = args;
            argStr = FormatArguments(_arguments);
        }

        public void OnEntry()
        {
            string argStr = FormatArguments(_arguments);
            _logger.Debug($"-->> Entering:\t{_method.Name} with arguments: {argStr}");
        }

        public void OnExit()
        {
            string argStr = FormatArguments(_arguments);
            _logger.Debug($"<<-- Exiting:\t{_method.Name} with arguments: {argStr}");
        }

        public void OnException(Exception exception)
        {
            _logger.Error($"-!!- Exception:\t{_method.Name} with arguments: {argStr}\tMessage: {exception.Message}");
        }
        public string FormatArguments(object[] args)
        {
            if (args == null || args.Length == 0)
                return "(no arguments)";

            var formatted = new List<string>();
            foreach (var arg in args)
            {
                if (arg == null)
                {
                    formatted.Add("null");
                }
                else if (arg.GetType().IsPrimitive || arg is string)
                {
                    formatted.Add(arg.ToString());
                }
                else
                {
                    var type = arg.GetType();

                    // 安全读取属性
                    var props = type
                        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        .Where(p => p.CanRead && p.GetIndexParameters().Length == 0) // ✅ 跳过索引器
                        .Select(p =>
                        {
                            try
                            {
                                return $"{p.Name}={p.GetValue(arg)}";
                            }
                            catch
                            {
                                return $"{p.Name}=<error>";
                            }
                        });

                    // 安全读取字段
                    var fields = type
                        .GetFields(BindingFlags.Public | BindingFlags.Instance)
                        .Select(f =>
                        {
                            try
                            {
                                return $"{f.Name}={f.GetValue(arg)}";
                            }
                            catch
                            {
                                return $"{f.Name}=<error>";
                            }
                        });

                    formatted.Add($"{type.Name}{{{string.Join(", ", props.Concat(fields))}}}");
                }
            }

            return string.Join("; ", formatted);
        }

    }
    /// <summary>
    /// 再封装Serilog，避免直接使用Serilog的API
    /// </summary>
    public class SerilogLoggerService : ILoggerService
    {
        private readonly ILogger _logger;
        public static long _sendCounter = 0;


        public SerilogLoggerService(ILogger logger)
        {
            _logger = logger;
        }
        public void Info(string message) => _logger.Information($"第{Interlocked.Increment(ref _sendCounter)}次记录:\n"+message);
        public void Error(string message, Exception ex = null) => _logger.Error(ex, message);
        public void Debug(string message) => _logger.Debug(message);
        public void Warn(string message) => _logger.Warning(message);
    }
    public interface ILoggerService
    {
        void Info(string message);
        void Error(string message, Exception ex = null);
        void Debug(string message);
        void Warn(string message);
    }
    public static class LogHelper
    {
        private static readonly Dictionary<string, ILogger> _loggers = new();
        public static SerilogLoggerService GetLogger(string name, string filePath)
        {
            if (_loggers.ContainsKey(name))
                return new SerilogLoggerService(_loggers[name]);

            var logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(filePath, rollingInterval: RollingInterval.Day,
                 restrictedToMinimumLevel: LogEventLevel.Debug)
                .WriteTo.Console(restrictedToMinimumLevel: LogEventLevel.Information)
                .CreateLogger();

            _loggers[name] = logger;
            return new SerilogLoggerService(_loggers[name]);
        }
        public static SerilogLoggerService GetAopLogger()
        {
            return GetLogger("AOPLogger", "logs/Aop.log");//AOP专用不对外开放使用的日志
        }
        public static void DisposeAll()
        {
            foreach (var logger in _loggers.Values)
            {
                (logger as IDisposable)?.Dispose();
            }

            _loggers.Clear();
        }
    }
}

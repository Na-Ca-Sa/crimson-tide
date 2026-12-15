using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;

internal static class CompareUnityScene
{
    private static readonly string[] Fields = {
        "classification", "gameObject", "component", "unityClassId",
        "localFileId", "field", "beforeType", "afterType", "before", "after"
    };

    private static string Encode(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));
    }

    private static int Main(string[] args)
    {
        try
        {
            Assembly.LoadFrom(Path.GetFullPath(args[0]));
            Assembly assembly = Assembly.LoadFrom(Path.GetFullPath(args[1]));
            Type editor = assembly.GetType("CrimsonTideSeaDepthStageOne", true);
            Type checkpoint = editor.GetNestedType("Checkpoint", BindingFlags.NonPublic);
            MethodInfo compare = editor.GetMethod("CompareScenes", BindingFlags.NonPublic | BindingFlags.Static);
            const BindingFlags fields = BindingFlags.Public | BindingFlags.Instance;
            for (int i = 2; i < args.Length; i += 3)
            {
                object result = Activator.CreateInstance(checkpoint, true);
                Exception error = null;
                try
                {
                    compare.Invoke(null, new[] {
                        result, File.ReadAllText(args[i + 1]), File.ReadAllText(args[i + 2]), (object)false, null
                    });
                }
                catch (TargetInvocationException invocation)
                {
                    error = invocation.InnerException ?? invocation;
                }

                Console.WriteLine("BEGIN\t" + Encode(args[i]));
                foreach (object diff in (IEnumerable)checkpoint.GetField("differences", fields).GetValue(result))
                {
                    var data = new string[Fields.Length];
                    for (int j = 0; j < Fields.Length; j++)
                    {
                        object value = diff.GetType().GetField(Fields[j], fields).GetValue(diff);
                        data[j] = Encode((string)value);
                    }
                    Console.WriteLine("DIFF\t" + string.Join("\t", data));
                }
                if (error != null)
                    Console.WriteLine("ERROR\t" + Encode(error.ToString()));
                Console.WriteLine("END");
            }
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}

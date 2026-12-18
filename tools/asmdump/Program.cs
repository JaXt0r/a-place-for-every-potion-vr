using System.Reflection;
// usage: asmdump <dir-with-dlls> <regex on full type name> [members-regex]
Console.Error.WriteLine("args=" + args.Length);
try { Run(args); } catch (Exception ex) { Console.Error.WriteLine(ex); }
static void Run(string[] args) {
var dir = args[0]; var rx = new System.Text.RegularExpressions.Regex(args[1]);
var mrx = args.Length > 2 ? new System.Text.RegularExpressions.Regex(args[2]) : null;
var paths = Directory.GetFiles(dir, "*.dll").Concat(Directory.GetFiles(Path.GetDirectoryName(typeof(object).Assembly.Location), "*.dll"))
  .Concat(args.Length > 3 ? Directory.GetFiles(args[3], "*.dll") : Array.Empty<string>()).GroupBy(Path.GetFileName).Select(g => g.First());
using var mlc = new MetadataLoadContext(new PathAssemblyResolver(paths), "mscorlib");
const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
foreach (var f in Directory.GetFiles(dir, "*.dll")) {
  Assembly a; try { a = mlc.LoadFromAssemblyPath(f); } catch { continue; }
  Type[] ts; try { ts = a.GetTypes(); } catch (ReflectionTypeLoadException e) { ts = e.Types.Where(t => t != null).ToArray(); }
  foreach (var t in ts) {
    string fn; try { fn = t.FullName; } catch { continue; } if (!rx.IsMatch(fn ?? "")) continue;
    string bt = ""; try { bt = t.BaseType?.FullName; } catch {}
    Console.WriteLine($"== {t.FullName} : {bt}  [{Path.GetFileName(f)}]");
    MemberInfo[] ms; try { ms = t.GetMembers(F); } catch { continue; }
    foreach (var m in ms) {
      string s; try {
        s = m switch {
          MethodInfo mi => $"  M {(mi.IsStatic?"static ":"")}{mi.ReturnType.Name} {mi.Name}({string.Join(", ", mi.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name))})",
          PropertyInfo pi => $"  P {pi.PropertyType.Name} {pi.Name}",
          FieldInfo fi => $"  F {(fi.IsStatic?"static ":"")}{fi.FieldType.Name} {fi.Name}",
          ConstructorInfo => null,
          _ => null };
      } catch (Exception e) { s = $"  ? {m.Name} ({e.GetType().Name})"; }
      if (s == null || s.Contains("NativeFieldInfoPtr") || s.Contains("NativeMethodInfoPtr") || s.Contains(" get_") || s.Contains(" set_")) continue;
      if (mrx != null && !mrx.IsMatch(s)) continue;
      Console.WriteLine(s);
    }
  }
}

}

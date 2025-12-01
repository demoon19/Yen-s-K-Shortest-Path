using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace YensKShortestPaths
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Yen's K-Shortest Paths - Visualisasi");
            Console.Write("Masukkan jumlah kampus: ");
            if (!int.TryParse(Console.ReadLine(), out int n) || n <= 0)
            {
                Console.WriteLine("Input jumlah kampus tidak valid");
                return;
            }

            var names = new List<string>();
            for (int i = 0; i < n; i++)
            {
                Console.Write($"Masukkan nama kampus ke-{i + 1}: ");
                string? nm = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(nm))
                {
                    Console.WriteLine("Nama tidak boleh kosong");
                    return;
                }
                names.Add(nm.Trim());
            }

            double[,] adj = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    adj[i, j] = double.PositiveInfinity;

            Console.WriteLine("Masukkan jarak antar kampus. Isi 0 bila tidak terhubung.");
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    Console.Write($"Jarak {names[i]} - {names[j]} (km): ");
                    var s = Console.ReadLine();
                    if (!double.TryParse(s, out double w) || w <= 0)
                    {
                        adj[i, j] = double.PositiveInfinity;
                        adj[j, i] = double.PositiveInfinity;
                    }
                    else
                    {
                        adj[i, j] = w;
                        adj[j, i] = w;
                    }
                }
            }

            Console.Write("Masukkan nama kampus asal: ");
            string? srcName = Console.ReadLine();
            Console.Write("Masukkan nama kampus tujuan: ");
            string? dstName = Console.ReadLine();
            int src = names.IndexOf((srcName ?? "").Trim());
            int dst = names.IndexOf((dstName ?? "").Trim());
            if (src < 0 || dst < 0)
            {
                Console.WriteLine("Nama kampus tidak ditemukan");
                return;
            }

            int K = 3; // jumlah ranking yang dihasilkan
            var graph = new Graph(n, adj, names);
            var yens = new YensAlgorithm(graph);
            var result = yens.KShortestPaths(src, dst, K);

            Console.WriteLine("Menghitung rute...");
            if (result.Count == 0)
            {
                Console.WriteLine("Tidak ditemukan jalur.");
                return;
            }

            // Tampilkan ranking 1..K
            Console.WriteLine("Hasil ranking rute terpendek:");
            int show = Math.Min(K, result.Count);
            for (int i = 0; i < show; i++)
            {
                var p = result[i];
                double total = Math.Round(p.Cost, 2);
                string routeNames = string.Join(" -> ", p.Nodes.Select(idx => names[idx]));
                Console.WriteLine($"{i + 1}. {routeNames}");
                Console.WriteLine($"   Total jarak: {total} km");
            }

            // Gunakan jalur teratas untuk visualisasi
            var shortest = result[0];
            double shortestTotal = Math.Round(shortest.Cost, 2);
            string shortestRouteNames = string.Join(" -> ", shortest.Nodes.Select(i => names[i]));

            VisualizeStraightConnect3(names, adj, result, src, dst, "graph.html", "Yen's K-Shortest Paths - Kampus", shortestRouteNames, shortestTotal);
            Console.WriteLine("Visualisasi dibuat: graph.html");
        }

        // Visualisasi: garis LURUS, tiap node maksimal 3 koneksi.
        static void VisualizeStraightConnect3(List<string> names, double[,] adj, List<Path> paths, int startIdx, int endIdx, string filename, string titlePrefix, string routeNames, double totalKm)
        {
            int n = names.Count;

            // build nodes
            var nodes = new List<Dictionary<string, object>>();
            for (int i = 0; i < n; i++)
            {
                nodes.Add(new Dictionary<string, object>
                {
                    ["id"] = i,
                    ["label"] = names[i],
                    ["shape"] = "circle",
                    ["size"] = 28,
                    ["font"] = new Dictionary<string, object> { ["size"] = 13, ["color"] = "#ffffff", ["face"] = "Arial" },
                    ["color"] = new Dictionary<string, object> { ["background"] = "#2f86d6", ["border"] = "#1f2a44" }
                });
            }
            // start/end colors
            nodes[startIdx]["color"] = new Dictionary<string, object> { ["background"] = "#27ae60", ["border"] = "#0f2a20" };
            nodes[endIdx]["color"] = new Dictionary<string, object> { ["background"] = "#c0392b", ["border"] = "#3a1a1a" };

            // build edges: ensure degree<=3 for each node
            var edges = new List<Dictionary<string, object>>();
            int[] degree = new int[n];
            var edgeSet = new HashSet<string>(); // keep undirected uniqueness

            for (int i = 0; i < n; i++)
            {
                // gather neighbors with finite weight
                var neighbors = new List<(int j, double w)>();
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    double w = adj[i, j];
                    if (!double.IsInfinity(w)) neighbors.Add((j, w));
                }

                // choose nearest neighbors ascending
                foreach (var nb in neighbors.OrderBy(x => x.w).Take(10)) // look up to 10 to find available partners
                {
                    if (degree[i] >= 3) break;

                    int j = nb.j;
                    string key = i < j ? $"{i}-{j}" : $"{j}-{i}";
                    if (edgeSet.Contains(key)) continue;
                    if (degree[j] >= 3) continue; // keep partner degree <=3

                    // add edge
                    edgeSet.Add(key);
                    degree[i]++; degree[j]++;
                    edges.Add(new Dictionary<string, object> {
                        ["from"] = i,
                        ["to"] = j,
                        ["label"] = $"{Math.Round(nb.w,1)} km",
                        ["font"] = new Dictionary<string, object> { ["align"] = "top", ["size"] = 11, ["color"] = "#e9eef2", ["face"] = "Arial", ["strokeWidth"] = 0 },
                        ["color"] = "#7f8c8d",
                        ["width"] = 1.4
                    });
                }
            }

            // prepare JSON
            string nodesJson = JsonSerializer.Serialize(nodes);
            string edgesJson = JsonSerializer.Serialize(edges);
            string pathsJson = JsonSerializer.Serialize(paths.Select(p => p.Nodes).ToList());
            string titleText = titlePrefix + " - Jalur Terpendek: " + routeNames;
            string subtitle = "Total Jarak: " + totalKm + " km";

            // html parts
            string htmlStart =
@"<!doctype html>
<html>
<head>
<meta charset='utf-8'/>
<title>Visualisasi Graf</title>
<script src='https://unpkg.com/vis-network@9.1.2/dist/vis-network.min.js'></script>
<style>
  body { margin:0; background:#1f2d3a; color:#fff; font-family: Arial, sans-serif; }
  #top { text-align:center; padding:18px 10px 6px 10px; }
  #title { font-size:20px; font-weight:400; margin-bottom:6px; color:#f5f7fa }
  #subtitle { font-size:13px; color:#cbd5df; margin-bottom:8px }
  #mynetwork { width:100%; height:78vh; }
  .legend { position:absolute; left:16px; top:120px; background:#ffffff; color:#222; padding:10px; border-radius:6px; box-shadow:0 2px 6px rgba(0,0,0,0.25) }
  .legend .row { margin:6px 0; font-size:13px; font-weight:400 }
  .sw { display:inline-block; width:16px; height:12px; margin-right:8px; vertical-align:middle; border-radius:3px }
  .note { position:absolute; right:18px; top:120px; color:#cbd5df; font-size:12px; background:rgba(255,255,255,0.03); padding:8px; border-radius:6px }
</style>
</head>
<body>
<div id='top'>
  <div id='title'>" + System.Net.WebUtility.HtmlEncode(titleText) + @"</div>
  <div id='subtitle'>" + System.Net.WebUtility.HtmlEncode(subtitle) + @"</div>
</div>
<div id='mynetwork'></div>
<div class='legend'>
  <div style='font-weight:400;margin-bottom:6px'>Keterangan</div>
  <div class='row'><span class='sw' style='background:#27ae60;border:1px solid #0f2a20'></span> Start node</div>
  <div class='row'><span class='sw' style='background:#c0392b;border:1px solid #3a1a1a'></span> End node</div>
  <div class='row'><span class='sw' style='background:#2f86d6;border:1px solid #1f2a44'></span> Other nodes</div>
  <div class='row'><span class='sw' style='background:#d63031;border:1px solid #802020'></span> Shortest path</div>
  <div style='margin-top:8px;font-size:12px;color:#555'>Setiap node tampilkan sampai 3 koneksi terdekat</div>
</div>
<div class='note'>Klik node atau edge untuk detail. Label jarak tidak ditebalkan.</div>

<script>
";

            string htmlMiddle = "const nodes = " + nodesJson + ";\n"
                + "const edges = " + edgesJson + ";\n"
                + "const paths = " + pathsJson + ";\n"
                + "const container = document.getElementById('mynetwork');\n"
                + "const visNodes = new vis.DataSet(nodes);\n"
                + "const visEdges = new vis.DataSet(edges);\n"
                + "const data = { nodes: visNodes, edges: visEdges };\n";

            string htmlEnd =
"const options = {\n"
+ "  physics: { stabilization: true, barnesHut: { gravitationalConstant: -20000 } },\n"
+ "  nodes: { borderWidthSelected:2 },\n"
+ "  edges: { smooth: false, color: { inherit: false }, font: { color: '#e9eef2', size: 11 } },\n"
+ "  interaction: { hover: true }\n"
+ "};\n"
+ "const network = new vis.Network(container, data, options);\n"
+ "const path0 = paths.length > 0 ? paths[0] : [];\n"
+ "for (let k = 0; k < path0.length - 1; k++) {\n"
+ "  const a = path0[k], b = path0[k+1];\n"
+ "  const all = visEdges.get();\n"
+ "  for (const e of all) {\n"
+ "    if ((e.from === a && e.to === b) || (e.from === b && e.to === a)) {\n"
+ "      visEdges.update({ id: e.id, color: { color: '#d63031' }, width: 4 });\n"
+ "    }\n"
+ "  }\n"
+ "}\n"
+ "for (const v of path0) {\n"
+ "  if (v === " + startIdx + " || v === " + endIdx + ") continue;\n"
+ "  visNodes.update({ id: v, color: { background: '#ff7675', border: '#3a1a1a' } });\n"
+ "}\n"
+ "network.on('stabilizationIterationsDone', function() { network.setOptions({ physics: false }); });\n"
+ "network.fit();\n"
+ "network.on('click', function(params) {\n"
+ "  if (params.edges && params.edges.length > 0) {\n"
+ "    const eid = params.edges[0];\n"
+ "    const e = visEdges.get(eid);\n"
+ "    alert('Tepi: ' + e.from + ' - ' + e.to + '\\nJarak: ' + e.label);\n"
+ "  } else if (params.nodes && params.nodes.length > 0) {\n"
+ "    const nid = params.nodes[0];\n"
+ "    const neighbors = visEdges.get().filter(e => e.from === nid || e.to === nid).map(e => {\n"
+ "      const other = e.from === nid ? e.to : e.from;\n"
+ "      return other + ' (' + e.label + ')';\n"
+ "    });\n"
+ "    alert('Node: ' + nid + '\\nNama: ' + visNodes.get(nid).label + '\\nTetangga terhubung: ' + neighbors.join(', '));\n"
+ "  }\n"
+ "});\n"
+ "</script>\n</body>\n</html>\n";

            string full = htmlStart + htmlMiddle + htmlEnd;
            File.WriteAllText(filename, full);

            try
            {
                Process.Start(new ProcessStartInfo { FileName = filename, UseShellExecute = true });
            }
            catch
            {
                Console.WriteLine("Buka file graph.html secara manual di browser jika tidak terbuka otomatis.");
            }
        }
    }

    // Graph, Dijkstra, Path, YensAlgorithm (tidak diubah, salin dari implementasi sebelumnya)

    public class Graph
    {
        public int N { get; }
        public double[,] Adj { get; }
        public List<string> Names { get; }

        public Graph(int n, double[,] adj, List<string> names)
        {
            N = n;
            Adj = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    Adj[i, j] = adj[i, j];
            Names = names;
        }

        public List<(int, double)> GetNeighbors(int u)
        {
            var list = new List<(int, double)>();
            for (int v = 0; v < N; v++)
                if (v != u && !double.IsInfinity(Adj[u, v]))
                    list.Add((v, Adj[u, v]));
            return list;
        }

        public Graph MakeCopy()
        {
            var adj2 = new double[N, N];
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                    adj2[i, j] = Adj[i, j];
            return new Graph(N, adj2, new List<string>(Names));
        }

        public void RemoveEdge(int u, int v)
        {
            Adj[u, v] = double.PositiveInfinity;
            Adj[v, u] = double.PositiveInfinity;
        }

        public void RemoveNodeOutgoingEdges(int u)
        {
            for (int v = 0; v < N; v++)
                Adj[u, v] = double.PositiveInfinity;
        }
    }

    public class DijkstraResult
    {
        public double[] Dist { get; set; } = Array.Empty<double>();
        public int[] Prev { get; set; } = Array.Empty<int>();
    }

    public static class Dijkstra
    {
        public static DijkstraResult Run(Graph g, int src)
        {
            int n = g.N;
            var dist = Enumerable.Repeat(double.PositiveInfinity, n).ToArray();
            var prev = Enumerable.Repeat(-1, n).ToArray();
            var used = new bool[n];
            dist[src] = 0;

            var pq = new SortedSet<(double, int)>(Comparer<(double, int)>.Create((a, b) =>
            {
                int cmp = a.Item1.CompareTo(b.Item1);
                if (cmp == 0) return a.Item2.CompareTo(b.Item2);
                return cmp;
            }));

            pq.Add((0.0, src));

            while (pq.Count > 0)
            {
                var cur = pq.Min;
                pq.Remove(cur);
                double d = cur.Item1;
                int u = cur.Item2;
                if (used[u]) continue;
                used[u] = true;

                foreach (var (v, w) in g.GetNeighbors(u))
                {
                    if (used[v]) continue;
                    double nd = d + w;
                    if (nd < dist[v])
                    {
                        dist[v] = nd;
                        prev[v] = u;
                        pq.Add((nd, v));
                    }
                }
            }

            return new DijkstraResult { Dist = dist, Prev = prev };
        }

        public static List<int> Reconstruct(int[] prev, int src, int dst)
        {
            var path = new List<int>();
            int cur = dst;
            while (cur != -1)
            {
                path.Add(cur);
                if (cur == src) break;
                cur = prev[cur];
            }
            path.Reverse();
            if (path.Count > 0 && path[0] == src) return path;
            return new List<int>();
        }
    }

    public class Path
    {
        public List<int> Nodes { get; set; } = new List<int>();
        public double Cost { get; set; } = double.PositiveInfinity;
    }

    public class YensAlgorithm
    {
        private Graph graph;

        public YensAlgorithm(Graph g)
        {
            graph = g;
        }

        public List<Path> KShortestPaths(int src, int dst, int K)
        {
            var result = new List<Path>();
            var candidates = new SortedSet<(double, Path)>(Comparer<(double, Path)>.Create((a, b) =>
            {
                int cmp = a.Item1.CompareTo(b.Item1);
                if (cmp == 0)
                {
                    string sa = string.Join(",", a.Item2.Nodes);
                    string sb = string.Join(",", b.Item2.Nodes);
                    return sa.CompareTo(sb);
                }
                return cmp;
            }));

            var d0 = Dijkstra.Run(graph, src);
            var p0 = Dijkstra.Reconstruct(d0.Prev, src, dst);
            if (p0.Count == 0) return result;
            result.Add(new Path { Nodes = p0, Cost = d0.Dist[dst] });

            for (int k = 1; k < K; k++)
            {
                for (int i = 0; i < result[k - 1].Nodes.Count - 1; i++)
                {
                    int spurNode = result[k - 1].Nodes[i];
                    var rootPath = result[k - 1].Nodes.Take(i + 1).ToList();
                    var gCopy = graph.MakeCopy();

                    foreach (var p in result)
                    {
                        if (p.Nodes.Count > i && rootPath.SequenceEqual(p.Nodes.Take(i + 1)))
                        {
                            gCopy.RemoveEdge(p.Nodes[i], p.Nodes[i + 1]);
                        }
                    }

                    foreach (var rp in rootPath)
                    {
                        if (rp != spurNode)
                        {
                            gCopy.RemoveNodeOutgoingEdges(rp);
                        }
                    }

                    var d = Dijkstra.Run(gCopy, spurNode);
                    var spur = Dijkstra.Reconstruct(d.Prev, spurNode, dst);
                    if (spur.Count == 0) continue;

                    var full = new List<int>(rootPath);
                    full.AddRange(spur.Skip(1));
                    double cost = PathCost(full);

                    if (!result.Any(r => r.Nodes.SequenceEqual(full)) &&
                        !candidates.Any(c => c.Item2.Nodes.SequenceEqual(full)))
                    {
                        candidates.Add((cost, new Path { Nodes = full, Cost = cost }));
                    }
                }

                if (candidates.Count == 0) break;
                var best = candidates.Min;
                candidates.Remove(best);
                result.Add(best.Item2);
            }

            return result;
        }

        private double PathCost(List<int> nodes)
        {
            double sum = 0;
            for (int i = 0; i < nodes.Count - 1; i++)
                sum += graph.Adj[nodes[i], nodes[i + 1]];
            return sum;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

// Specialize the owned PNB graph at build time. An ordinary Shader Graph Branch
// takes two computed inputs. A material float of zero still leaves both in the graph.
internal static class R36FordGraph
{
    internal static string ForFord(string source)
    {
        // Shader Graph stores a sequence of JSON objects, each with a top-level closing brace.
        var records = Regex.Split(source.Trim(), @"(?<=\n\})\s*(?=\{)");
        var objects = records.Select(ReadObject).ToArray();
        var byId = objects.ToDictionary(o => (string)o.Element("m_ObjectId"));
        var graph = objects[0];
        var nodes = graph.Element("m_Nodes");
        var edges = graph.Element("m_Edges");
        string Id(XElement reference) => (string)reference.Element("m_Id");
        string NodeAt(XElement edge, string end) => Id(edge.Element(end).Element("m_Node"));
        var off = new HashSet<string> { "_Enable_Distortion", "_Enable_Caustics", "_Enable_Global_Foam", "_Enable_Ocean_Wave" };
        var found = new HashSet<string>();
        var branches = new HashSet<string>();
        foreach (var edge in edges.Elements())
        {
            var node = byId[NodeAt(edge, "m_InputSlot")];
            if ((string)node.Element("m_Name") != "Branch" || (int)edge.Element("m_InputSlot").Element("m_SlotId") != 0) continue;
            var propertyRef = byId[NodeAt(edge, "m_OutputSlot")].Element("m_Property");
            if (propertyRef == null) continue;
            var property = byId[Id(propertyRef)];
            string key = (string)property.Element("m_OverrideReferenceName");
            if (string.IsNullOrEmpty(key)) key = (string)property.Element("m_DefaultReferenceName");
            if (!off.Contains(key)) continue;
            var predicate = node.Element("m_Slots").Elements().Select(s => byId[Id(s)]).Single(s => (int)s.Element("m_Id") == 0);
            if ((bool)predicate.Element("m_Value")) throw new InvalidDataException(key + " needs a false default.");
            branches.Add((string)node.Element("m_ObjectId"));
            found.Add(key);
        }
        if (!off.SetEquals(found)) throw new InvalidDataException("PNB water branch missing: " + string.Join(", ", off.Except(found)));

        // Disconnect Predicate (0) and True (1). False (2) retains its original
        // connection or typed constant, including the depth-based colour below refraction.
        edges.Elements().Where(e => branches.Contains(NodeAt(e, "m_InputSlot"))
            && (int)e.Element("m_InputSlot").Element("m_SlotId") <= 1).Remove();
        var inputs = edges.Elements().ToLookup(e => NodeAt(e, "m_InputSlot"), e => NodeAt(e, "m_OutputSlot"));
        var live = new HashSet<string>();
        void Visit(string id)
        {
            if (live.Add(id)) foreach (string input in inputs[id]) Visit(input);
        }
        foreach (var context in new[] { "m_VertexContext", "m_FragmentContext" })
            foreach (var block in graph.Element(context).Element("m_Blocks").Elements()) Visit(Id(block));
        if (live.Any(id => (string)byId[id].Element("m_Name") == "Scene Color"))
            throw new InvalidDataException("Ford water still depends on Scene Color.");

        var omit = new HashSet<string>();
        foreach (var reference in nodes.Elements().Where(r => !live.Contains(Id(r))).ToArray())
        {
            string id = Id(reference);
            omit.Add(id);
            foreach (var slot in byId[id].Element("m_Slots").Elements()) omit.Add(Id(slot));
            reference.Remove();
        }
        edges.Elements().Where(e => !live.Contains(NodeAt(e, "m_InputSlot"))).Remove();
        using var buffer = new MemoryStream();
        using (var writer = JsonReaderWriterFactory.CreateJsonWriter(buffer, Encoding.UTF8, false, true))
            graph.WriteTo(writer);
        records[0] = Encoding.UTF8.GetString(buffer.ToArray());
        return string.Join("\n\n", records.Where((_, i) => !omit.Contains((string)objects[i].Element("m_ObjectId")))) + "\n";
    }

    static XElement ReadObject(string json)
    {
        using var reader = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json), XmlDictionaryReaderQuotas.Max);
        return XElement.Load(reader);
    }
}

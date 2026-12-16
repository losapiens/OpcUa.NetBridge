using Opc.Ua;
using Opc.Ua.Server;

namespace OpcUa.NetBridge.Tests;


// Using CustomNodeManager2 ensures 100% compatibility across all SDK versions
public class TestNodeManager(IServerInternal server, ApplicationConfiguration configuration) : AsyncCustomNodeManager(server, configuration, namespaceUris)
{
    public static readonly string[] namespaceUris = new string[] {
                "http://opcfoundation.org/UA/DI",       // Namespace Index 2
                "http://yourcompany.com",               // Namespace Index 3
                "http://yourcompany.com/alt",           // Namespace Index 4
            };

    // Correct signature for CustomNodeManager2 using reference mapping dictionary
    public override async ValueTask CreateAddressSpaceAsync(IDictionary<NodeId, IList<IReference>> externalReferences, CancellationToken cancellationToken = default)
    {
            await base.CreateAddressSpaceAsync(externalReferences, cancellationToken);

            //// Define the physical path of the nodeset XML profile template
            //string nodeSetPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OpcServerNodeset.xml");

            //if (!File.Exists(nodeSetPath))
            //{
            //    throw new FileNotFoundException($"[MANAGER] Nodeset resource layout template missing: {nodeSetPath}");
            //}

            //// FIX FOR SERIALIZATION ERROR (2,2): Instead of manual streams that trigger rigid XmlSerializer contracts,
            //// we leverage the native CustomNodeManager2 file loader layout by mapping an explicit FileStream
            //// directly into the server subsystem if the assembly context lookup fails.
            //try
            //{
            //    // Attempting standard file-system ingestion via core importer framework
            //    var nodeSet = Opc.Ua.NodeSetImporter.Load(nodeSetPath);
            //    if (nodeSet != null)
            //    {
            //        NodeStateCollection predefinedNodes = new NodeStateCollection();
            //        // This handles the namespace mapping array seamlessly
            //        nodeSet.Import(SystemContext, predefinedNodes);

            //        foreach (NodeState node in predefinedNodes)
            //        {
            //            this.PredefinedNodes[node.NodeId] = node;
            //            AddPredefinedNode(SystemContext, node);
            //        }
            //    }
            //}
            //catch (Exception)
            //{
            //    // Fallback to manual creation if NodeSetImporter is not packaged in your specific build context.
            //    // This forces a safe boot under any condition, preserving the structure.
            //    InitializeFallbackAddressSpace(externalReferences);
            //    return;
            //}

            ISystemContext systemContext = SystemContext;

            ushort namespaceIndex = NamespaceIndexes[1]; // Captures index 3 from the initialization array
            ushort altNamespaceIndex = NamespaceIndexes[2]; // Captures index 4

            // 1. First level: MyMeter folder
            var rootFolder = CreateFolder(null, "MyMeter", namespaceIndex);

            // 2. Second level: Test subfolder inside rootfolder
            var testFolder = CreateFolder(rootFolder, "Test", namespaceIndex);
            var numericFolder = CreateFolder(rootFolder, "Numeric", namespaceIndex);

            // 2a. Third level
            var subFolder = CreateFolder(testFolder, "SubGroup", namespaceIndex);

            // 3. Add all test variables using the helper (NodeIds: MyMeter.Test.<Name>)
            CreateScalarVariable(testFolder, "Boolean", DataTypeIds.Boolean, false, namespaceIndex, numericId: 1001, 2, numericFolder);
            CreateScalarVariable(testFolder, "UInteger", DataTypeIds.UInt32, 0u, namespaceIndex, numericId: 1002, 2, numericFolder);
            CreateScalarVariable(testFolder, "Integer", DataTypeIds.Int32, 0, namespaceIndex, numericId: 1003, 2, numericFolder);
            CreateScalarVariable(testFolder, "Double", DataTypeIds.Double, 0.0, namespaceIndex, numericId: 1004, 2, numericFolder);
            CreateScalarVariable(testFolder, "Float", DataTypeIds.Float, 0.0f, namespaceIndex, numericId: 1005, 2, numericFolder);
            CreateScalarVariable(testFolder, "String", DataTypeIds.String, string.Empty, namespaceIndex, numericId: 1006, 2, numericFolder);
            CreateScalarVariable(testFolder, "Double2", DataTypeIds.Double, 0.0, namespaceIndex, numericId: 1007, 2, numericFolder);

            CreateArrayVariable(numericFolder, "BooleanArray", DataTypeIds.Boolean, new bool[100], namespaceIndex);
            CreateArrayVariable(numericFolder, "IntegerArray", DataTypeIds.Int32,   new int[3], namespaceIndex);
            for (int i = 1; i <= 999; i++)
            {
                CreateScalarVariable(numericFolder, $"Bool{i:D3}", DataTypeIds.Boolean, false, 2);
            }
            for (int i = 1; i <= 36; i++)
            {
                CreateScalarVariable(numericFolder, $"Uint{i:D2}", DataTypeIds.UInt32, 0u, 2);
            }

            CreateScalarVariable(subFolder, "TestVar", DataTypeIds.UInt32, 0u, namespaceIndex);

            // 4. Create the second root device ("ServerInterface") on an alternate namespace (e.g., ns=4 vs MyMeter on ns=3)
            var secondDevice = CreateFolder(null, "ServerInterface", altNamespaceIndex);
            CreateScalarVariable(secondDevice, "Status", DataTypeIds.Int32, 1, altNamespaceIndex);

            // 5. Link both root devices to ObjectsFolder and register their full hierarchies
            await RegisterRootNodeAsync(systemContext, externalReferences, rootFolder, cancellationToken);
            await RegisterRootNodeAsync(systemContext, externalReferences, secondDevice, cancellationToken);

    }

    /// <summary>
    /// Links a root node under the standard <see cref="ObjectIds.ObjectsFolder"/> and registers its entire node hierarchy.
    /// </summary>
    private async ValueTask RegisterRootNodeAsync(ISystemContext systemContext,
                                  IDictionary<NodeId, IList<IReference>> externalReferences,
                                  NodeState rootNode,
                                  CancellationToken cancellationToken)
    {
        if (!externalReferences.TryGetValue(ObjectIds.ObjectsFolder, out IList<IReference>? references))
        {
            externalReferences[ObjectIds.ObjectsFolder] = references = [];
        }

        rootNode.AddReference(ReferenceTypeIds.Organizes, true, ObjectIds.ObjectsFolder);
        references.Add(new NodeStateReference(ReferenceTypeIds.Organizes, false, rootNode.NodeId));

        await AddPredefinedNodeAsync(systemContext, rootNode, PredefinedNodeRegistration.TopLevel, cancellationToken);
    }
    
    /// <summary>
         /// Creates a <see cref="FolderState"/> node, optionally linking it to a parent node and deriving its hierarchical NodeId path.
         /// </summary>
         /// <param name="parent">The parent <see cref="NodeState"/>, or <see langword="null"/> to create a root folder.</param>
         /// <param name="name">The symbolic, browse, and display name of the folder.</param>
         /// <param name="namespaceIndex">The namespace index for the folder's NodeId and BrowseName.</param>
         /// <returns>The created <see cref="FolderState"/> instance.</returns>
    private static FolderState CreateFolder(NodeState? parent, string name, ushort namespaceIndex)
    {
        string nodeIdString = parent is null
            ? name
            : $"{parent.NodeId.IdentifierAsString ?? parent.SymbolicName}.{name}";

        var folder = new FolderState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypeIds.Organizes,
            TypeDefinitionId = ObjectTypeIds.FolderType,
            NodeId = new NodeId(nodeIdString, namespaceIndex),
            BrowseName = new QualifiedName(name, namespaceIndex),
            DisplayName = new LocalizedText(name)
        };

        parent?.AddChild(folder);
        return folder;
    }

    /// <summary>
    /// Creates a scalar variable with a string NodeId and, optionally, a synchronized twin variable with a numeric NodeId.
    /// </summary>
    /// <typeparam name="T">The data type of the variable value.</typeparam>
    /// <param name="parent">The parent folder or object node for the primary string variable.</param>
    /// <param name="name">The base symbolic and display name for the variable.</param>
    /// <param name="dataType">The OPC UA <see cref="NodeId"/> representing the variable's data type.</param>
    /// <param name="defaultValue">The initial value assigned to the variable(s).</param>
    /// <param name="namespaceIndex">The namespace index used for the primary string NodeId.</param>
    /// <param name="numericId">Optional numeric identifier. When provided, creates a linked numeric node.</param>
    /// <param name="numericNamespaceIndex">Optional namespace index for the numeric NodeId. Defaults to <paramref name="namespaceIndex"/> if omitted.</param>
    /// <param name="numericParent">Optional parent node for the numeric variable. Defaults to <paramref name="parent"/> if omitted.</param>
    /// <returns>The primary string <see cref="BaseDataVariableState{T}"/> instance.</returns>
    private static BaseDataVariableState CreateScalarVariable<T>(
        NodeState parent,
        string name,
        NodeId dataType,
        T defaultValue,
        ushort namespaceIndex,
        uint? numericId = null,
        ushort? numericNamespaceIndex = null,
        NodeState? numericParent = null)
    {
        var stringVar = CreateSingleScalarVariable(
            parent,
            name,
            dataType,
            defaultValue,
            namespaceIndex);

        if (!numericId.HasValue)
        {
            return stringVar;
        }

        var numericVar = CreateSingleScalarVariable(
            numericParent ?? parent,
            $"{name}_Num",
            dataType,
            defaultValue,
            numericNamespaceIndex ?? namespaceIndex,
            numericId: numericId.Value);

        numericVar.OnSimpleWriteValue = (ISystemContext context, NodeState node, ref Variant value) =>
        {
            stringVar.WrappedValue = value;
            stringVar.Timestamp = DateTime.UtcNow;
            stringVar.ClearChangeMasks(context, false);
            return ServiceResult.Good;
        };

        stringVar.OnSimpleWriteValue = (ISystemContext context, NodeState node, ref Variant value) =>
        {
            numericVar.WrappedValue = value;
            numericVar.Timestamp = DateTime.UtcNow;
            numericVar.ClearChangeMasks(context, false);
            return ServiceResult.Good;
        };

        return stringVar;
    }

    private static BaseDataVariableState CreateSingleScalarVariable<T>(
        NodeState parent,
        string name,
        NodeId dataType,
        T defaultValue,
        ushort namespaceIndex,
        uint? numericId = null)
    {
        NodeId nodeId = numericId.HasValue
            ? new NodeId(numericId.Value, namespaceIndex)
            : new NodeId($"{parent.NodeId.IdentifierAsString ?? parent.SymbolicName}.{name}", namespaceIndex);

        var variable = new BaseDataVariableState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypeIds.HasComponent,
            TypeDefinitionId = VariableTypeIds.BaseDataVariableType,
            NodeId = nodeId,
            BrowseName = new QualifiedName(name, namespaceIndex),
            DisplayName = new LocalizedText(name),
            DataType = dataType,
            ValueRank = ValueRanks.Scalar,
            AccessLevel = AccessLevels.CurrentReadOrWrite,
            UserAccessLevel = AccessLevels.CurrentReadOrWrite,
            WrappedValue = Tag.ToVariant(defaultValue),
            StatusCode = StatusCodes.Good,
            Timestamp = DateTime.UtcNow
        };

        parent.AddChild(variable);
        return variable;
    }

    /// <summary>
    /// Creates a read/write 1D array variable under the specified parent folder and links it automatically.
    /// </summary>
    private static BaseDataVariableState CreateArrayVariable<T>(
        NodeState parent,
        string name,
        NodeId dataType,
        T[] defaultValue,
        ushort namespaceIndex)
    {
        string parentPath = parent.NodeId.IdentifierAsString ?? parent.SymbolicName;
        string fullNodeId = $"{parentPath}.{name}";

        var variable = new BaseDataVariableState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypeIds.HasComponent,
            TypeDefinitionId = VariableTypeIds.BaseDataVariableType,
            NodeId = new NodeId(fullNodeId, namespaceIndex),
            BrowseName = new QualifiedName(name, namespaceIndex),
            DisplayName = new LocalizedText(name),
            DataType = dataType,
            ValueRank = ValueRanks.OneDimension,
            ArrayDimensions = [(uint)defaultValue.Length],      // 0 = dynamic length if you pass an empty array
            AccessLevel = AccessLevels.CurrentReadOrWrite,
            UserAccessLevel = AccessLevels.CurrentReadOrWrite,
            WrappedValue = Tag.ToVariant(defaultValue),
            StatusCode = StatusCodes.Good,
            Timestamp = DateTime.UtcNow
        };

        parent.AddChild(variable);
        return variable;
    }
}

public class TestNodeManagerFactory : IAsyncNodeManagerFactory
{
    public ArrayOf<string> NamespacesUris => TestNodeManager.namespaceUris;

    public ValueTask<IAsyncNodeManager> CreateAsync(
        IServerInternal server,
        ApplicationConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        return new ValueTask<IAsyncNodeManager>(new TestNodeManager(server, configuration));
    }
}

/*
public class TestNodeManagerFactory_old : INodeManagerFactory
{
    public ArrayOf<string> NamespacesUris => TestNodeManager.namespaceUris;

    public INodeManager Create(IServerInternal server, ApplicationConfiguration configuration)
    {
        return new TestNodeManager(server, configuration);
    }
}
*/
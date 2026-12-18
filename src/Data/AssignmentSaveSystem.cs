using System;
using System.Collections.Generic;
using System.Reflection;
using Colossal.Serialization.Entities;
using Game;
using TrafficLightAssigner.Systems;
using Unity.Collections;
using Unity.Entities;

namespace TrafficLightAssigner.Data
{
    public partial class AssignmentSaveSystem : GameSystemBase, IDefaultSerializable
    {
        private const string EntityFormatV1 = "TLA.EntityReferences.1";
        private const string EntityFormatV2 = "TLA.EntityReferences.2";
        private const int ReferenceBytes = 3 * sizeof(int);

        protected override void OnUpdate() { }

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            var mirror = World.GetExistingSystemManaged<PropSignalMirrorSystem>();
            mirror?.ResolveLegacyAssignments();
            mirror?.DescribeRecoveredAssignments();
            writer.Write(EntityFormatV2);
            writer.Write(AssignmentStore.All.Count);
            foreach (var assignment in AssignmentStore.All)
            {
                writer.Write(Existing(assignment.Node));
                writer.Write(Existing(assignment.Lane));
                writer.Write(Existing(assignment.Prop));
                writer.Write(assignment.entityBound);
                writer.Write(assignment.movement);
                writer.Write(assignment.phaseIndex);
                writer.Write(assignment.approach);
                writer.Write(assignment.exit);
                writer.Write(assignment.turn);
                writer.Write(assignment.laneNumber);

                if (assignment.entityBound) continue;
                writer.Write(assignment.NodePosition);
                writer.Write(assignment.PropPosition);
                writer.Write(assignment.propRotY);
                writer.Write(assignment.laneStart);
                writer.Write(assignment.laneEnd);
                writer.Write(assignment.propPrefab ?? string.Empty);
            }
        }

        private Entity Existing(Entity entity) => entity != Entity.Null && EntityManager.Exists(entity) ? entity : Entity.Null;

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out string header);
            switch (header)
            {
                case EntityFormatV2:
                    ReadRecords(reader);
                    break;
                case EntityFormatV1:
                    ReadVersionOne(reader);
                    break;
                default:
                    AssignmentStore.Deserialize(header);
                    break;
            }
        }

        private static void ReadRecords<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out int count);
            var assignments = new List<Assignment>();
            for (int i = 0; i < count; i++)
            {
                var assignment = new Assignment();
                ReadReferences(reader, assignment);
                reader.Read(out assignment.entityBound);
                reader.Read(out assignment.movement);
                reader.Read(out assignment.phaseIndex);
                reader.Read(out assignment.approach);
                reader.Read(out assignment.exit);
                reader.Read(out assignment.turn);
                reader.Read(out assignment.laneNumber);
                if (!assignment.entityBound)
                {
                    reader.Read(out Unity.Mathematics.float3 node);
                    reader.Read(out Unity.Mathematics.float3 prop);
                    assignment.nodeX = node.x;
                    assignment.nodeY = node.y;
                    assignment.nodeZ = node.z;
                    assignment.propX = prop.x;
                    assignment.propY = prop.y;
                    assignment.propZ = prop.z;
                    reader.Read(out assignment.propRotY);
                    reader.Read(out assignment.laneStart);
                    reader.Read(out assignment.laneEnd);
                    reader.Read(out assignment.propPrefab);
                }
                assignments.Add(assignment);
            }
            AssignmentStore.ReplaceFromSave(assignments);
        }

        private static void ReadVersionOne<TReader>(TReader reader) where TReader : IReader
        {
            // V1 has no reference count. Use the enclosing game block size, since
            // Unity's JSON writer could omit the assignment list but still write the references.
            var positionField = typeof(TReader).GetField("m_Position", BindingFlags.Instance | BindingFlags.NonPublic);
            if (positionField?.GetValue(reader) is not NativeReference<int> position)
            {
                reader.Read(out string json);
                foreach (var item in AssignmentStore.Deserialize(json, withEntityReferences: true))
                    ReadReferences(reader, item ?? new Assignment());
                AssignmentStore.RemoveInvalidRecords();
                return;
            }

            int afterHeader = position.Value;
            position.Value -= sizeof(int) * 2 + EntityFormatV1.Length;
            var block = reader.Begin();
            position.Value = afterHeader;

            reader.Read(out string data);
            var metadata = AssignmentStore.Deserialize(data, withEntityReferences: true);
            int remaining = Math.Max(0, block.m_Position - position.Value);
            int referenceCount = remaining / ReferenceBytes;
            var assignments = new List<Assignment>();
            for (int i = 0; i < referenceCount; i++)
            {
                var assignment = i < metadata.Count ? metadata[i] : null;
                bool recover = assignment == null;
                assignment ??= new Assignment();
                ReadReferences(reader, assignment);
                if (recover)
                {
                    // Phase-only assignments did not store a lane or phase in the entity tuple.
                    if (assignment.Lane == Entity.Null) continue;
                    assignment.entityBound = true;
                    assignment.movement = true;
                    assignment.NeedsLaneDescription = true;
                }
                assignments.Add(assignment);
            }
            reader.End(block);
            AssignmentStore.ReplaceFromSave(assignments);
        }

        private static void ReadReferences<TReader>(TReader reader, Assignment assignment) where TReader : IReader
        {
            reader.Read(out assignment.Node);
            reader.Read(out assignment.Lane);
            reader.Read(out assignment.Prop);
        }

        public void SetDefaults(Context context) => AssignmentStore.Unload();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FirstResponse
{
    public sealed class SkinSurface : MonoBehaviour
    {
        [Serializable]
        public struct Binding
        {
            public int a, b, c;
            public Vector3 weights;
        }

        [Serializable]
        public sealed class Mark
        {
            public Transform target;
            public Binding binding;
            public Vector3 longitudinal;
            public float offset;
            public Transform axisStart, axisEnd;
        }

        public SkinnedMeshRenderer source;
        public Transform frame;
        public Mark[] marks;
        Mesh baked, supportMesh;
        readonly List<Vector3> vertices = new();
        readonly List<Vector3> normals = new();

        public void Align()
        {
            if (!source || marks == null) return;
            if (baked == null) baked = new Mesh { name = "Current casualty contact surface" };
            source.BakeMesh(baked);
            baked.GetVertices(vertices);
            baked.GetNormals(normals);
            foreach (var mark in marks)
            {
                var b = mark.binding;
                Vector3 point = vertices[b.a] * b.weights.x + vertices[b.b] * b.weights.y + vertices[b.c] * b.weights.z;
                Vector3 normal = normals[b.a] * b.weights.x + normals[b.b] * b.weights.y + normals[b.c] * b.weights.z;
                normal = source.transform.TransformDirection(normal).normalized;
                Vector3 axis = mark.axisStart && mark.axisEnd ? mark.axisEnd.position - mark.axisStart.position :
                    frame.TransformDirection(mark.longitudinal);
                Vector3 direction = Vector3.ProjectOnPlane(axis, normal).normalized;
                if (direction.sqrMagnitude < .1f) direction = Vector3.ProjectOnPlane(frame.right, normal).normalized;
                mark.target.SetPositionAndRotation(source.transform.position + source.transform.rotation * point + normal * mark.offset,
                    Quaternion.LookRotation(direction, normal));
            }
        }

        public float LowestPoint(SkinnedMeshRenderer shoes)
        {
            float minimum = MinHeight(source.transform, vertices);
            if (!shoes) return minimum;
            if (supportMesh == null) supportMesh = new Mesh { name = "Skinned footwear contact" };
            shoes.BakeMesh(supportMesh);
            supportMesh.GetVertices(supportVertices);
            return Mathf.Min(minimum, MinHeight(shoes.transform, supportVertices));
        }

        readonly List<Vector3> supportVertices = new();

        static float MinHeight(Transform mesh, List<Vector3> points)
        {
            float minimum = float.PositiveInfinity;
            Vector3 up = Quaternion.Inverse(mesh.rotation) * Vector3.up;
            foreach (Vector3 point in points) minimum = Mathf.Min(minimum, Vector3.Dot(up, point));
            return mesh.position.y + minimum;
        }

        public static bool AimAt(Transform target, Ray ray, float width, float length)
        {
            if (!target || Vector3.Dot(ray.direction, target.up) >= -.035f || !new Plane(target.up, target.position).Raycast(ray, out float distance) || distance > 2.35f) return false;
            Vector3 local = target.InverseTransformPoint(ray.GetPoint(distance));
            return Mathf.Abs(local.x) <= width * .5f && Mathf.Abs(local.z) <= length * .5f;
        }

        void OnDestroy()
        {
            if (baked) Destroy(baked);
            if (supportMesh) Destroy(supportMesh);
        }
    }
}

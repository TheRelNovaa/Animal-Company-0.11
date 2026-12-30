using System.Runtime.CompilerServices;
using UnityEngine;

namespace AnimalCompany.AvatarSystem
{
	public static class GarmentRefit
	{
		public static GarmentRefitPreProcessResult PreProcessGarment(Matrix4x4 garmentToCageMatrix, Vector3[] cageVertices, int[] cageTriangles, Mesh garmentMesh)
		{
			GarmentRefitPreProcessResult result = new GarmentRefitPreProcessResult();
			Vector3[] vertices = garmentMesh.vertices;
			Vector3[] closestPoints = new Vector3[vertices.Length];
			int[] closestTriangles = new int[vertices.Length];
			Vector3[] displacements = new Vector3[vertices.Length];
			for (int i = 0; i < vertices.Length; i++)
			{
				vertices[i] = garmentToCageMatrix.MultiplyPoint3x4(vertices[i]);
			}
			float[] minSqrDistances = new float[displacements.Length];
			for (int i = 0; i < minSqrDistances.Length; i++)
			{
				minSqrDistances[i] = float.MaxValue;
			}
			for (int t = 0; t < cageTriangles.Length; t += 3)
			{
				Vector3 a = cageVertices[cageTriangles[t]];
				Vector3 b = cageVertices[cageTriangles[t + 1]];
				Vector3 c = cageVertices[cageTriangles[t + 2]];
				Vector3 ab = b - a;
				Vector3 bc = c - b;
				Vector3 ca = a - c;
				Vector3 normal = Vector3.Cross(ab.normalized, bc.normalized).normalized;
				for (int i = 0; i < vertices.Length; i++)
				{
					Vector3 p = vertices[i];
					Vector3 closest = p - normal * Vector3.Dot(normal, p - a);
					Vector3 displacement;
					float sqrDistance;
					if (Vector3.Dot(Vector3.Cross(normal, ab), closest - a) < 0f
						|| Vector3.Dot(Vector3.Cross(normal, bc), closest - b) < 0f
						|| Vector3.Dot(Vector3.Cross(normal, ca), closest - c) < 0f)
					{
						Vector3 onAB = a + ab * Mathf.Clamp01(Vector3.Dot(ab, closest - a) / ab.sqrMagnitude);
						Vector3 onBC = b + bc * Mathf.Clamp01(Vector3.Dot(bc, closest - b) / bc.sqrMagnitude);
						Vector3 onCA = c + ca * Mathf.Clamp01(Vector3.Dot(ca, closest - c) / ca.sqrMagnitude);
						float sqrAB = (p - onAB).sqrMagnitude;
						float sqrBC = (p - onBC).sqrMagnitude;
						float sqrCA = (p - onCA).sqrMagnitude;
						if (sqrAB < sqrBC && sqrAB < sqrCA)
						{
							closest = onAB;
							sqrDistance = sqrAB;
						}
						else if (sqrBC < sqrAB && sqrBC < sqrCA)
						{
							closest = onBC;
							sqrDistance = sqrBC;
						}
						else
						{
							closest = onCA;
							sqrDistance = sqrCA;
						}
						displacement = p - closest;
					}
					else
					{
						displacement = p - closest;
						sqrDistance = displacement.sqrMagnitude;
					}
					if (sqrDistance < minSqrDistances[i])
					{
						minSqrDistances[i] = sqrDistance;
						closestPoints[i] = closest;
						closestTriangles[i] = t;
						displacements[i] = displacement;
					}
				}
			}
			result.verticesCageSpace = vertices;
			result.closestCagePoints = closestPoints;
			result.displacementVectors = displacements;
			result.closestCageTriangle = closestTriangles;
			return result;
		}

		public static void Refit(GarmentRefitPreProcessResult cache, Vector3[] cageVerticesBase, Vector3[] cageVerticesTarget, int[] cageTriangles, Mesh garmentMeshWarped)
		{
			for (int i = 0; i < cache.verticesCageSpace.Length; i++)
			{
				int t = cache.closestCageTriangle[i];
				int i0 = cageTriangles[t];
				int i1 = cageTriangles[t + 1];
				int i2 = cageTriangles[t + 2];
				Vector3 warped = TransformPointToDistortedTriangle(cache.closestCagePoints[i], cageVerticesBase[i0], cageVerticesBase[i1], cageVerticesBase[i2], cageVerticesTarget[i0], cageVerticesTarget[i1], cageVerticesTarget[i2]);
				cache.verticesCageSpace[i] = warped + cache.displacementVectors[i];
			}
			garmentMeshWarped.SetVertices(cache.verticesCageSpace);
			garmentMeshWarped.UploadMeshData(false);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector3 TransformPointToDistortedTriangle(Vector3 pv, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 t0, Vector3 t1, Vector3 t2)
		{
			Vector3 e1 = v1 - v0;
			Vector3 e2 = v2 - v0;
			float area = Vector3.Cross(e1, e2).magnitude;
			Vector3 p = pv - v0;
			float w1 = Vector3.Cross(p, e2).magnitude / area;
			float w2 = Vector3.Cross(e1, p).magnitude / area;
			return t0 * (1f - w2 - w1) + t1 * w1 + t2 * w2;
		}
	}
}

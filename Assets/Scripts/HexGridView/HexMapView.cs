using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RaggedBanner.HexGrid.Unity
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class HexMapView : MonoBehaviour
    {
        const float _halfSqrt3 = 0.8660254037844386f;
        const float _blockedOutlineScale = 0.85f;
        const int _verticesPerCell = 12;
        static readonly int _baseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int _colorId = Shader.PropertyToID("_Color");

        static readonly Vector3[] _cornerDirections =
        {
            new Vector3(0f, 0f, 1f),
            new Vector3(-_halfSqrt3, 0f, 0.5f),
            new Vector3(-_halfSqrt3, 0f, -0.5f),
            new Vector3(0f, 0f, -1f),
            new Vector3(_halfSqrt3, 0f, -0.5f),
            new Vector3(_halfSqrt3, 0f, 0.5f)
        };

        [SerializeField]
        [Min(0)]
        int _width = 8;

        [SerializeField]
        [Min(0)]
        int _height = 8;

        [SerializeField]
        [Min(0.0001f)]
        float _hexSize = 1f;

        [SerializeField]
        Material _lineMaterial;

        [SerializeField]
        Material _blockedLineMaterial;

        [SerializeField]
        Color _blockedLineColor = Color.red;

        readonly HashSet<HexCoordinate> _blockedCells = new HashSet<HexCoordinate>();
        Mesh _gridMesh;
        MeshFilter _meshFilter;
        MeshRenderer _meshRenderer;
        MaterialPropertyBlock _blockedProperties;
        bool _showBlockedCells;

        public int Width => _width;
        public int Height => _height;
        public float HexSize => _hexSize;

        void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();
            _gridMesh = CreateGridMesh(_width, _height);
            _meshFilter.sharedMesh = _gridMesh;
            ApplyMaterials();
        }

        void OnDestroy()
        {
            if (_gridMesh == null)
            {
                return;
            }

            if (_meshFilter != null && _meshFilter.sharedMesh == _gridMesh)
            {
                _meshFilter.sharedMesh = null;
            }

            if (Application.isPlaying)
            {
                Destroy(_gridMesh);
            }
            else
            {
                DestroyImmediate(_gridMesh);
            }
        }

        public HexCoordinate WorldToAxial(Vector3 worldPosition)
        {
            Vector3 localPosition = transform.InverseTransformPoint(worldPosition);
            Vector2 positionXZ = new Vector2(localPosition.x, localPosition.z);
            return HexLayout.LocalToAxial(positionXZ, _hexSize);
        }

        public bool TryResize(int newWidth, int newHeight)
        {
            if (newWidth < 0 || newHeight < 0
                || (long)newWidth * newHeight > int.MaxValue / (_verticesPerCell * 2)
                || _hexSize <= 0f || float.IsNaN(_hexSize) || float.IsInfinity(_hexSize)
                || _meshFilter == null)
            {
                return false;
            }

            if (_width == newWidth && _height == newHeight)
            {
                return true;
            }

            Mesh nextMesh = CreateGridMesh(newWidth, newHeight);
            Mesh previousMesh = _gridMesh;
            _meshFilter.sharedMesh = nextMesh;
            _gridMesh = nextMesh;
            _width = newWidth;
            _height = newHeight;

            if (previousMesh != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(previousMesh);
                }
                else
                {
                    DestroyImmediate(previousMesh);
                }
            }

            return true;
        }

        public bool IsBlocked(HexCoordinate coordinate)
        {
            return _blockedCells.Contains(coordinate);
        }

        public void SetBlockedCells(IReadOnlyList<HexCoordinate> blockedCells, bool showBlockedCells)
        {
            _blockedCells.Clear();

            for (int i = 0; blockedCells != null && i < blockedCells.Count; i++)
            {
                _blockedCells.Add(blockedCells[i]);
            }

            _showBlockedCells = showBlockedCells;

            if (_gridMesh != null)
            {
                SetGridIndices(_gridMesh, _width, _height);
            }

            if (_meshRenderer != null)
            {
                ApplyMaterials();
            }
        }

        public bool IsValid(HexCoordinate coordinate)
        {
            return coordinate.Q >= 0
                && coordinate.Q < _width
                && coordinate.R >= 0
                && coordinate.R < _height;
        }

        public Vector3 AxialToWorld(HexCoordinate coordinate)
        {
            Vector2 positionXZ = HexLayout.AxialToLocal(coordinate, _hexSize);
            Vector3 localPosition = new Vector3(positionXZ.x, 0f, positionXZ.y);
            return transform.TransformPoint(localPosition);
        }

        void OnDrawGizmos()
        {
            if (Application.isPlaying || _width <= 0 || _height <= 0 || _hexSize <= 0f)
            {
                return;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.green;

            try
            {
                for (int r = 0; r < _height; r++)
                {
                    for (int q = 0; q < _width; q++)
                    {
                        HexCoordinate coordinate = new HexCoordinate(q, r);

                        if (!_blockedCells.Contains(coordinate))
                        {
                            DrawCell(coordinate);
                        }
                    }
                }
            }
            finally
            {
                Gizmos.matrix = previousMatrix;
                Gizmos.color = previousColor;
            }
        }

        void DrawCell(HexCoordinate coordinate)
        {
            Vector2 centerXZ = HexLayout.AxialToLocal(coordinate, _hexSize);
            Vector3 center = new Vector3(centerXZ.x, 0.01f, centerXZ.y);

            for (int index = 0; index < _cornerDirections.Length; index++)
            {
                int nextIndex = (index + 1) % _cornerDirections.Length;
                Vector3 start = center + _cornerDirections[index] * _hexSize;
                Vector3 end = center + _cornerDirections[nextIndex] * _hexSize;
                Gizmos.DrawLine(start, end);
            }
        }

        void ApplyMaterials()
        {
            Material blockedMaterial = _blockedLineMaterial != null ? _blockedLineMaterial : _lineMaterial;
            _meshRenderer.sharedMaterials = new[] { _lineMaterial, blockedMaterial };

            if (_blockedProperties == null)
            {
                _blockedProperties = new MaterialPropertyBlock();
            }

            _blockedProperties.Clear();

            if (_blockedLineMaterial == null)
            {
                _blockedProperties.SetColor(_baseColorId, _blockedLineColor);
                _blockedProperties.SetColor(_colorId, _blockedLineColor);
            }

            _meshRenderer.SetPropertyBlock(_blockedProperties, 1);
        }

        Mesh CreateGridMesh(int width, int height)
        {
            int cellCount = checked(width * height);
            int vertexCount = checked(cellCount * _verticesPerCell);
            Vector3[] vertices = new Vector3[vertexCount];
            int cellIndex = 0;

            for (int r = 0; r < height && width > 0; r++)
            {
                for (int q = 0; q < width; q++)
                {
                    Vector2 centerXZ = HexLayout.AxialToLocal(new HexCoordinate(q, r), _hexSize);
                    Vector3 center = new Vector3(centerXZ.x, 0.01f, centerXZ.y);
                    int vertexStart = cellIndex * _verticesPerCell;

                    for (int cornerIndex = 0; cornerIndex < _cornerDirections.Length; cornerIndex++)
                    {
                        Vector3 corner = _cornerDirections[cornerIndex] * _hexSize;
                        vertices[vertexStart + cornerIndex] = center + corner;
                        vertices[vertexStart + _cornerDirections.Length + cornerIndex] = center + corner * _blockedOutlineScale;
                    }

                    cellIndex++;
                }
            }

            Mesh mesh = new Mesh
            {
                name = "Hex Grid Lines"
            };

            try
            {
                if (vertexCount > ushort.MaxValue)
                {
                    mesh.indexFormat = IndexFormat.UInt32;
                }

                mesh.vertices = vertices;
                SetGridIndices(mesh, width, height);
                mesh.RecalculateBounds();
                return mesh;
            }
            catch
            {
                if (Application.isPlaying)
                {
                    Destroy(mesh);
                }
                else
                {
                    DestroyImmediate(mesh);
                }

                throw;
            }
        }

        void SetGridIndices(Mesh mesh, int width, int height)
        {
            int blockedCount = 0;

            foreach (HexCoordinate coordinate in _blockedCells)
            {
                if (coordinate.Q >= 0 && coordinate.Q < width && coordinate.R >= 0 && coordinate.R < height)
                {
                    blockedCount++;
                }
            }

            int cellCount = width * height;
            int segmentIndexCount = _cornerDirections.Length * 2;
            int[] passableIndices = new int[(cellCount - blockedCount) * segmentIndexCount];
            int[] blockedIndices = new int[_showBlockedCells ? blockedCount * segmentIndexCount : 0];
            int passableCursor = 0;
            int blockedCursor = 0;
            int cellIndex = 0;

            for (int r = 0; r < height && width > 0; r++)
            {
                for (int q = 0; q < width; q++)
                {
                    int vertexStart = cellIndex * _verticesPerCell;
                    cellIndex++;

                    if (!_blockedCells.Contains(new HexCoordinate(q, r)))
                    {
                        AddOutline(passableIndices, ref passableCursor, vertexStart);
                    }
                    else if (_showBlockedCells)
                    {
                        AddOutline(blockedIndices, ref blockedCursor, vertexStart + _cornerDirections.Length);
                    }
                }
            }

            mesh.subMeshCount = 2;
            mesh.SetIndices(passableIndices, MeshTopology.Lines, 0, false);
            mesh.SetIndices(blockedIndices, MeshTopology.Lines, 1, false);
        }

        static void AddOutline(int[] indices, ref int cursor, int vertexStart)
        {
            for (int cornerIndex = 0; cornerIndex < _cornerDirections.Length; cornerIndex++)
            {
                int nextCornerIndex = (cornerIndex + 1) % _cornerDirections.Length;
                indices[cursor++] = vertexStart + cornerIndex;
                indices[cursor++] = vertexStart + nextCornerIndex;
            }
        }
    }
}

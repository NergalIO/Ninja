using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
 
namespace Ninja.Lighting
{
    /// <summary>
    /// Запекание "свет/тень" в виде объёмного Mesh (тонкая экструзия по Z), чтобы можно было
    /// быстро проверять позицию через MeshCollider.
    ///
    /// Логика:
    /// - Берём bounds из Tilemap на слое Floor
    /// - Делим bounds на ячейки с cellSize
    /// - Для каждой ячейки берём центр и проверяем каждый Light2D (Point):
    ///   - Raycast2D от источника света до центра по obstaclesMask
    ///   - Если нет препятствия и центр в outerRadius => ячейка "освещена"
    /// - Из освещённых ячеек собираем прямоугольники (merging) и запекаем их в mesh-объём
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshCollider))]
    public sealed class ShadowVolumeBaker2D : MonoBehaviour
    {
        public enum BoundsSourceMode
        {
            /// <summary>Найти один "лучший" Tilemap на слое Floor (по name hint + размеру).</summary>
            AutoFindSingleFloorTilemap = 0,
            /// <summary>Найти ВСЕ Tilemap на слое Floor и объединить их bounds.</summary>
            AutoFindAllFloorTilemaps = 1,
            /// <summary>Использовать явно заданный Tilemap.</summary>
            ExplicitTilemap = 2,
            /// <summary>Использовать явно заданный список Tilemap.</summary>
            ExplicitTilemaps = 3,
        }
 
        [Header("Bounds Source")]
        [SerializeField] private BoundsSourceMode boundsSourceMode = BoundsSourceMode.AutoFindAllFloorTilemaps;
        [SerializeField] private Tilemap explicitFloorTilemap;
        [SerializeField] private List<Tilemap> explicitFloorTilemaps = new List<Tilemap>();
        [SerializeField] private string floorLayerName = "Floor";
        [SerializeField] private string floorTilemapNameHint = "Floor";
        [SerializeField] private bool compressTilemapBoundsInEditor = true;
 
        [Header("Grid Settings")]
        [Min(0.01f)]
        [SerializeField] private float cellSize = 1f;
 
        [Header("Lighting Settings")]
        [SerializeField] private bool includeInactiveLights = false;
        [Tooltip("Если включено, учитываются только Light2D.LightType.Point.")]
        [SerializeField] private bool onlyPointLights = true;
 
        [Header("Obstacles / Raycast")]
        [SerializeField] private LayerMask obstaclesMask;
        [Tooltip("Насколько сдвигать старт луча от источника света, чтобы не ловить коллайдеры у самого света.")]
        [Min(0f)]
        [SerializeField] private float rayStartOffset = 0.01f;
 
        [Header("Baked Volume")]
        [Tooltip("Толщина объёма по Z. Должна перекрывать Z проверяемых объектов (обычно z=0).")]
        [Min(0.001f)]
        [SerializeField] private float volumeThickness = 1f;
        [Tooltip("Центр объёма по Z (обычно 0).")]
        [SerializeField] private float volumeCenterZ = 0f;
        [Tooltip("Делать ли MeshCollider триггером. В Unity триггеры на concave MeshCollider не поддерживаются — нужен convex.")]
        [SerializeField] private bool colliderIsTrigger = false;
        [Tooltip("Если включено и colliderIsTrigger=true, то Bake принудительно включит convex у MeshCollider. Внимание: convex может не сработать на слишком сложной сетке.")]
        [SerializeField] private bool forceConvexWhenTrigger = false;
        [Tooltip("Если задан Mesh asset, Bake будет обновлять его (удобно для сохранения в проекте).")]
        [SerializeField] private Mesh targetMeshAsset;
 
        [Header("Debug")]
        [SerializeField] private bool showGizmos = true;
        [SerializeField] private Color gizmoBoundsColor = new Color(0f, 1f, 1f, 0.4f);
        [SerializeField] private Color gizmoLitColor = new Color(1f, 1f, 0f, 0.15f);
        [SerializeField] private bool gizmoDrawLitCells = false;
        [SerializeField] private int gizmoMaxLitCells = 2000;
 
        [Header("Bake Result (read-only)")]
        [SerializeField] private int bakedCellsX;
        [SerializeField] private int bakedCellsY;
        [SerializeField] private int bakedLitCellCount;
        [SerializeField] private Bounds bakedWorldBounds;
        [Tooltip("Запечённые данные освещения по ячейкам (row-major: y * bakedCellsX + x).")]
        [SerializeField] private byte[] bakedLitData;
 
        private MeshFilter _meshFilter;
        private MeshCollider _meshCollider;
 
        private bool[,] _lit;
        private Vector2 _gridOrigin;
        private int _gridSizeX;
        private int _gridSizeY;
 
        public float CellSize => cellSize;
        public Bounds BakedWorldBounds => bakedWorldBounds;
        public int LitCellCount => bakedLitCellCount;
 
        private void Awake()
        {
            EnsureComponents();
            if (obstaclesMask == 0)
                obstaclesMask = LayerMask.GetMask("Obstacles");
        }
 
        private void OnEnable()
        {
            EnsureComponents();
            ShadowRuntimeAPI.Register(this);
        }
 
        private void OnDisable()
        {
            ShadowRuntimeAPI.Unregister(this);
        }
 
        private void EnsureComponents()
        {
            if (_meshFilter == null)
                _meshFilter = GetComponent<MeshFilter>();
            if (_meshCollider == null)
                _meshCollider = GetComponent<MeshCollider>();
        }
 
        [ContextMenu("Bake Shadow Volume (2D)")]
        public void Bake()
        {
            EnsureComponents();
 
            List<Tilemap> floors = ResolveFloorTilemaps();
            if (floors == null || floors.Count == 0)
            {
                Debug.LogError($"[{nameof(ShadowVolumeBaker2D)}] Floor Tilemap not found. Set ExplicitTilemap or check floorLayerName.", this);
                return;
            }
 
            if (!TryGetWorldBoundsFromTilemaps(floors, out var worldMin, out var worldMax))
            {
                Debug.LogError($"[{nameof(ShadowVolumeBaker2D)}] Failed to calculate bounds from Tilemap(s).", this);
                return;
            }
 
            bakedWorldBounds = new Bounds((worldMin + worldMax) * 0.5f, (worldMax - worldMin));
 
            var size = worldMax - worldMin;
            _gridSizeX = Mathf.Max(1, Mathf.CeilToInt(size.x / cellSize));
            _gridSizeY = Mathf.Max(1, Mathf.CeilToInt(size.y / cellSize));
            _gridOrigin = new Vector2(worldMin.x, worldMin.y);
 
            bakedCellsX = _gridSizeX;
            bakedCellsY = _gridSizeY;
 
            _lit = new bool[_gridSizeX, _gridSizeY];
            bakedLitData = new byte[_gridSizeX * _gridSizeY];
            bakedLitCellCount = 0;
 
            var lights = GatherLights();
            if (lights.Count == 0)
            {
                Debug.LogWarning($"[{nameof(ShadowVolumeBaker2D)}] No Light2D found (or all filtered out). Baking empty volume.", this);
            }
 
            int dataIndex = 0;
            for (int y = 0; y < _gridSizeY; y++)
            {
                for (int x = 0; x < _gridSizeX; x++)
                {
                    Vector2 cellCenter = CellCenterWorld(x, y);
                    bool isLit = IsCellLit(cellCenter, lights);
                    _lit[x, y] = isLit;
                    if (isLit) bakedLitCellCount++;
                    bakedLitData[dataIndex++] = isLit ? (byte)1 : (byte)0;
                }
            }
 
            var mesh = (targetMeshAsset != null) ? targetMeshAsset : new Mesh();
            mesh.name = "BakedShadowVolume2D";
            BuildMeshFromLitGrid(mesh);
 
            _meshFilter.sharedMesh = mesh;
 
            _meshCollider.sharedMesh = null; // force refresh
            if (colliderIsTrigger)
            {
                if (forceConvexWhenTrigger)
                {
                    _meshCollider.convex = true;
                    _meshCollider.isTrigger = true;
                }
                else
                {
                    // Unity limitation: concave MeshCollider cannot be a trigger.
                    _meshCollider.convex = false;
                    _meshCollider.isTrigger = false;
                    Debug.LogWarning(
                        $"[{nameof(ShadowVolumeBaker2D)}] colliderIsTrigger=true, но concave MeshCollider не может быть Trigger. " +
                        $"Оставляю isTrigger=false. Если вам нужен Trigger — включите forceConvexWhenTrigger (с учётом ограничений convex).",
                        this
                    );
                }
            }
            else
            {
                _meshCollider.convex = false;
                _meshCollider.isTrigger = false;
            }
            _meshCollider.sharedMesh = mesh;
 
#if UNITY_EDITOR
            if (targetMeshAsset != null)
            {
                UnityEditor.EditorUtility.SetDirty(targetMeshAsset);
                UnityEditor.AssetDatabase.SaveAssetIfDirty(targetMeshAsset);
            }
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
 
        /// <summary>
        /// Проверка: точка в "свету" (внутри baked-объёма).
        /// </summary>
        public bool IsLit(Vector3 worldPosition, float epsilon = 0.0005f)
        {
            EnsureComponents();
 
            // Приводим точку в плоскость/объём baked коллайдера (центр по Z).
            worldPosition.z = volumeCenterZ;
 
            // 1) Предпочтительно: проверка по baked grid (быстро и одинаково работает для concave/convex).
            if (bakedLitData != null && bakedCellsX > 0 && bakedCellsY > 0 && bakedLitData.Length == bakedCellsX * bakedCellsY)
            {
                // bounds могут иметь нулевую толщину по Z (tilemap bounds), поэтому проверяем по XY.
                var b = bakedWorldBounds;
                float minX = b.min.x;
                float minY = b.min.y;
                float maxX = b.max.x;
                float maxY = b.max.y;

                if (worldPosition.x < minX || worldPosition.x > maxX || worldPosition.y < minY || worldPosition.y > maxY)
                    return false;

                int x = Mathf.FloorToInt((worldPosition.x - minX) / cellSize);
                int y = Mathf.FloorToInt((worldPosition.y - minY) / cellSize);

                // Точки ровно на max границе могут дать индекс == size, считаем их внутри последней ячейки.
                if (x == bakedCellsX) x = bakedCellsX - 1;
                if (y == bakedCellsY) y = bakedCellsY - 1;

                if (x < 0 || y < 0 || x >= bakedCellsX || y >= bakedCellsY)
                    return false;

                return bakedLitData[(y * bakedCellsX) + x] != 0;
            }

            // 2) Фоллбек: проверка через MeshCollider (если bakedLitData отсутствуют).
            if (_meshCollider == null || _meshCollider.sharedMesh == null)
                return false;

            if (!_meshCollider.bounds.Contains(worldPosition))
                return false;

            try
            {
                Vector3 closest = _meshCollider.ClosestPoint(worldPosition);
                return (closest - worldPosition).sqrMagnitude <= (epsilon * epsilon);
            }
            catch (Exception)
            {
                // concave MeshCollider -> ClosestPoint запрещён, используем raycast parity test.
                return IsPointInsideMeshColliderByRaycast(worldPosition);
            }
        }

        private bool IsPointInsideMeshColliderByRaycast(Vector3 worldPosition)
        {
            if (_meshCollider == null) return false;

            var bounds = _meshCollider.bounds;
            // Быстрый отсеиватель по bounds
            if (!bounds.Contains(worldPosition)) return false;

            // Parity test: считаем пересечения луча с mesh до точки.
            // Стартуем гарантированно "слева" от bounds, чтобы не зависеть от того,
            // лежит точка на поверхности или нет.
            const float step = 0.0005f;
            const int maxHits = 128;

            int hitCount = 0;
            Vector3 origin = new Vector3(bounds.min.x - 0.01f, worldPosition.y, worldPosition.z);

            for (int i = 0; i < maxHits; i++)
            {
                float maxDistance = (worldPosition.x - origin.x) + 0.01f;
                if (maxDistance <= 0f) break;

                Ray ray = new Ray(origin, Vector3.right);
                if (!_meshCollider.Raycast(ray, out RaycastHit hit, maxDistance))
                    break;

                hitCount++;
                origin = hit.point + Vector3.right * step;
            }

            // Нечётное количество пересечений => точка внутри.
            return (hitCount % 2) == 1;
        }
 
        private List<Light2D> GatherLights()
        {
            var result = new List<Light2D>(64);
            // Более совместимый API (подходит для Unity/URP, где FindObjectsByType overload'ы могут отличаться).
            Light2D[] all = UnityEngine.Object.FindObjectsOfType<Light2D>(includeInactiveLights);
 
            foreach (var l in all)
            {
                if (l == null) continue;
                if (!includeInactiveLights && (!l.enabled || !l.gameObject.activeInHierarchy)) continue;
 
                // Global свет не имеет радиуса (и не подходит под требуемую логику).
                if (l.lightType == Light2D.LightType.Global)
                    continue;
 
                if (onlyPointLights && l.lightType != Light2D.LightType.Point)
                    continue;
 
                result.Add(l);
            }
 
            return result;
        }
 
        private bool IsCellLit(Vector2 cellCenter, List<Light2D> lights)
        {
            for (int i = 0; i < lights.Count; i++)
            {
                var light = lights[i];
                if (light == null) continue;
 
                Vector2 lightPos = light.transform.position;
                Vector2 toCenter = cellCenter - lightPos;
                float dist = toCenter.magnitude;
 
                float outerRadius = light.pointLightOuterRadius;
                if (dist > outerRadius)
                    continue;
 
                // Угол (если это spot/pizza slice на базе Point light).
                if (light.pointLightOuterAngle < 360f)
                {
                    Vector2 dirToPoint = toCenter / Mathf.Max(0.0001f, dist);
                    // URP 2D: направление spot-PointLight задаётся осью Transform.up.
                    // (В этой сцене у spot lights rotation ~180° по Z, поэтому up корректно даёт "вниз".)
                    Vector2 lightDirection = (Vector2)light.transform.up;
                    float angle = Vector2.Angle(lightDirection, dirToPoint);
                    float outerAngleHalf = light.pointLightOuterAngle * 0.5f;
                    if (angle > outerAngleHalf)
                        continue;
                }
 
                Vector2 dir = toCenter / Mathf.Max(0.0001f, dist);
                Vector2 origin = lightPos + dir * rayStartOffset;
                float rayLen = Mathf.Max(0f, dist - rayStartOffset);
 
                // "Если raycast ... попадает в центр ячейки" => в физике это означает "по пути нет препятствия".
                RaycastHit2D hit = Physics2D.Raycast(origin, dir, rayLen, obstaclesMask);
                if (hit.collider != null)
                    continue; // заблокировано препятствием
 
                return true;
            }
 
            return false;
        }
 
        private Vector2 CellCenterWorld(int x, int y)
        {
            float cx = _gridOrigin.x + (x + 0.5f) * cellSize;
            float cy = _gridOrigin.y + (y + 0.5f) * cellSize;
            return new Vector2(cx, cy);
        }
 
        private void BuildMeshFromLitGrid(Mesh mesh)
        {
            float z0 = volumeCenterZ - volumeThickness * 0.5f;
            float z1 = volumeCenterZ + volumeThickness * 0.5f;
 
            var verts = new List<Vector3>(1024);
            var tris = new List<int>(2048);
 
            bool[,] visited = new bool[_gridSizeX, _gridSizeY];
 
            int maxLitToDraw = bakedLitCellCount;
 
            for (int y = 0; y < _gridSizeY; y++)
            {
                for (int x = 0; x < _gridSizeX; x++)
                {
                    if (!_lit[x, y] || visited[x, y])
                        continue;
 
                    // Greedy merge rectangle.
                    int w = 1;
                    while (x + w < _gridSizeX && _lit[x + w, y] && !visited[x + w, y])
                        w++;
 
                    int h = 1;
                    bool canExpand = true;
                    while (y + h < _gridSizeY && canExpand)
                    {
                        for (int xi = 0; xi < w; xi++)
                        {
                            if (!_lit[x + xi, y + h] || visited[x + xi, y + h])
                            {
                                canExpand = false;
                                break;
                            }
                        }
                        if (canExpand) h++;
                    }
 
                    for (int yy = 0; yy < h; yy++)
                    for (int xx = 0; xx < w; xx++)
                        visited[x + xx, y + yy] = true;
 
                    float x0 = _gridOrigin.x + x * cellSize;
                    float x1 = x0 + w * cellSize;
                    float y0 = _gridOrigin.y + y * cellSize;
                    float y1 = y0 + h * cellSize;
 
                    AddBoxXY(verts, tris, x0, x1, y0, y1, z0, z1);
                }
            }
 
            mesh.Clear();
            if (verts.Count > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
 
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0, true);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
 
        private static void AddBoxXY(List<Vector3> verts, List<int> tris, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            int v = verts.Count;
 
            // Bottom (z0)
            verts.Add(new Vector3(x0, y0, z0)); // 0
            verts.Add(new Vector3(x1, y0, z0)); // 1
            verts.Add(new Vector3(x1, y1, z0)); // 2
            verts.Add(new Vector3(x0, y1, z0)); // 3
            // Top (z1)
            verts.Add(new Vector3(x0, y0, z1)); // 4
            verts.Add(new Vector3(x1, y0, z1)); // 5
            verts.Add(new Vector3(x1, y1, z1)); // 6
            verts.Add(new Vector3(x0, y1, z1)); // 7
 
            // Bottom face (outward -Z)
            tris.Add(v + 0); tris.Add(v + 2); tris.Add(v + 1);
            tris.Add(v + 0); tris.Add(v + 3); tris.Add(v + 2);
 
            // Top face (outward +Z)
            tris.Add(v + 4); tris.Add(v + 5); tris.Add(v + 6);
            tris.Add(v + 4); tris.Add(v + 6); tris.Add(v + 7);
 
            // +Y side
            tris.Add(v + 3); tris.Add(v + 7); tris.Add(v + 6);
            tris.Add(v + 3); tris.Add(v + 6); tris.Add(v + 2);
 
            // -Y side
            tris.Add(v + 0); tris.Add(v + 1); tris.Add(v + 5);
            tris.Add(v + 0); tris.Add(v + 5); tris.Add(v + 4);
 
            // +X side
            tris.Add(v + 1); tris.Add(v + 2); tris.Add(v + 6);
            tris.Add(v + 1); tris.Add(v + 6); tris.Add(v + 5);
 
            // -X side
            tris.Add(v + 0); tris.Add(v + 4); tris.Add(v + 7);
            tris.Add(v + 0); tris.Add(v + 7); tris.Add(v + 3);
        }
 
        private List<Tilemap> ResolveFloorTilemaps()
        {
            if (boundsSourceMode == BoundsSourceMode.ExplicitTilemap)
                return explicitFloorTilemap != null ? new List<Tilemap> { explicitFloorTilemap } : new List<Tilemap>();
 
            if (boundsSourceMode == BoundsSourceMode.ExplicitTilemaps)
            {
                var list = new List<Tilemap>(explicitFloorTilemaps.Count);
                for (int i = 0; i < explicitFloorTilemaps.Count; i++)
                {
                    if (explicitFloorTilemaps[i] != null)
                        list.Add(explicitFloorTilemaps[i]);
                }
                return list;
            }
 
            int floorLayer = LayerMask.NameToLayer(floorLayerName);
            if (floorLayer < 0)
                return new List<Tilemap>();
 
            // В bake'е достаточно активных объектов сцены.
            Tilemap[] all = UnityEngine.Object.FindObjectsOfType<Tilemap>(false);
            if (boundsSourceMode == BoundsSourceMode.AutoFindAllFloorTilemaps)
            {
                var result = new List<Tilemap>(8);
                foreach (var tm in all)
                {
                    if (tm == null) continue;
                    if (tm.gameObject.layer != floorLayer) continue;
                    result.Add(tm);
                }
                return result;
            }
 
            // AutoFindSingleFloorTilemap
            Tilemap best = null;
            int bestScore = int.MinValue;
 
            foreach (var tm in all)
            {
                if (tm == null) continue;
                if (tm.gameObject.layer != floorLayer) continue;
 
                int score = 0;
                if (!string.IsNullOrEmpty(floorTilemapNameHint) && tm.gameObject.name.Equals(floorTilemapNameHint, StringComparison.OrdinalIgnoreCase))
                    score += 1000;
 
                // Небольшой бонус за заполненность (чтобы предпочесть "настоящий" Floor).
                var b = tm.cellBounds;
                score += Mathf.Clamp(b.size.x * b.size.y, 0, 500);
 
                if (score > bestScore)
                {
                    bestScore = score;
                    best = tm;
                }
            }
 
            return best != null ? new List<Tilemap> { best } : new List<Tilemap>();
        }
 
        private bool TryGetWorldBoundsFromTilemaps(IReadOnlyList<Tilemap> tilemaps, out Vector3 worldMin, out Vector3 worldMax)
        {
            worldMin = default;
            worldMax = default;
            if (tilemaps == null || tilemaps.Count == 0) return false;
 
            bool any = false;
            Vector3 minAll = default;
            Vector3 maxAll = default;
 
            for (int i = 0; i < tilemaps.Count; i++)
            {
                Tilemap tilemap = tilemaps[i];
                if (tilemap == null) continue;
 
#if UNITY_EDITOR
                if (!Application.isPlaying && compressTilemapBoundsInEditor)
                    tilemap.CompressBounds();
#endif
 
                BoundsInt cb = tilemap.cellBounds;
                if (cb.size.x <= 0 || cb.size.y <= 0)
                    continue;
 
                Vector3 min = tilemap.CellToWorld(cb.min);
                Vector3 max = tilemap.CellToWorld(cb.max);
 
                // В 2D обычно XY, z фиксированный.
                min.z = volumeCenterZ;
                max.z = volumeCenterZ;
 
                Vector3 minW = Vector3.Min(min, max);
                Vector3 maxW = Vector3.Max(min, max);
 
                if (!any)
                {
                    any = true;
                    minAll = minW;
                    maxAll = maxW;
                }
                else
                {
                    minAll = Vector3.Min(minAll, minW);
                    maxAll = Vector3.Max(maxAll, maxW);
                }
            }
 
            if (!any) return false;
 
            worldMin = minAll;
            worldMax = maxAll;
            return true;
        }
 
        private void OnDrawGizmosSelected()
        {
            if (!showGizmos)
                return;
 
            Gizmos.color = gizmoBoundsColor;
            Gizmos.DrawWireCube(bakedWorldBounds.center, bakedWorldBounds.size);
 
            if (!gizmoDrawLitCells || _lit == null)
                return;
 
            Gizmos.color = gizmoLitColor;
            int drawn = 0;
            for (int y = 0; y < _gridSizeY; y++)
            {
                for (int x = 0; x < _gridSizeX; x++)
                {
                    if (!_lit[x, y]) continue;
                    if (drawn++ >= gizmoMaxLitCells) return;
 
                    Vector2 c = CellCenterWorld(x, y);
                    Gizmos.DrawCube(new Vector3(c.x, c.y, volumeCenterZ), new Vector3(cellSize, cellSize, 0.001f));
                }
            }
        }
    }
}


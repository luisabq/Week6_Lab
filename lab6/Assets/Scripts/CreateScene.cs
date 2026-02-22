using System.Collections.Generic;
using UnityEngine;

public class CreateScene : MonoBehaviour
{
    // how big the base of the pyramid is (between 3 and 10)
    [Range(3, 10)]
    public int pyramidBaseSize = 6;

    // size of each cube block
    public float cubeSize = 1f;

    // small gap between cubes so you can tell they are individual blocks
    public float cubeSpacing = 0.1f;

    // forest settings
    public int numberOfTrees = 12;            // how many trees to generate
    public float minimumTreeDistance = 2f;    // how close trees can be to each other
    public Vector2 forestAreaSize = new Vector2(12f, 12f);
    public Vector3 forestCenterPosition = new Vector3(-6f, 0f, 0f);

    // ground settings
    public Vector2 groundDimensions = new Vector2(30f, 30f);

    // celestial / day-night settings
    public float dayNightSpeed = 0.35f;           
    public float orbitDistance = 14f;
    public float orbitHeight = 9f;
    public float rotationSpeed = 30f;
    public float daytimeLightIntensity = 1.15f;
    public float nighttimeLightIntensity = 0.1f;

    // parents 
    Transform groundParent;
    Transform forestParent;
    Transform pyramidParent;
    Transform celestialParent;

    // references 
    Transform celestialSphere;
    Light directionalLight;

    // simple materials 
    Material groundMaterial;
    Material trunkMaterial;
    Material leavesMaterial;

    void Start()
    {
        // delete old generated objects 
        RemoveOldObjects();

        // find the directional light in the scene 
        directionalLight = null;
        foreach (var light in FindObjectsOfType<Light>())
        {
            if (light.type == LightType.Directional)
            {
                directionalLight = light;
                break;
            }
        }

        CreateMaterials();
        CreateEmptyParents();
        CreateGround();
        CreateForest();
        CreatePyramid();
        CreateCelestialObject();
    }

    void Update()
    {
        // keep the celestial sphere moving + switch lighting between day/night
        UpdateDayNightCycle();
    }

    void RemoveOldObjects()
    {
        // clean up objects left 
        var g = GameObject.Find("Ground"); if (g) Destroy(g);
        var f = GameObject.Find("Forest"); if (f) Destroy(f);
        var p = GameObject.Find("Pyramid"); if (p) Destroy(p);
        var c = GameObject.Find("Celestial"); if (c) Destroy(c);
    }

    void CreateMaterials()
    {
        // URP Lit shader to fix pink materials 
        var shader = Shader.Find("Universal Render Pipeline/Lit");

        groundMaterial = new Material(shader);
        groundMaterial.color = new Color(0.65f, 0.25f, 0.25f);

        trunkMaterial = new Material(shader);
        trunkMaterial.color = new Color(0.35f, 0.2f, 0.1f);

        leavesMaterial = new Material(shader);
        leavesMaterial.color = new Color(0.15f, 0.75f, 0.2f);
    }

    void CreateEmptyParents()
    {
        // empty game objects (keep the hierarchy organized)
        groundParent = new GameObject("Ground").transform;
        forestParent = new GameObject("Forest").transform;
        pyramidParent = new GameObject("Pyramid").transform;
        celestialParent = new GameObject("Celestial").transform;
    }

    void CreateGround()
    {
        // create a plane/ scale it to chosen size
        GameObject groundPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        groundPlane.name = "GroundPlane";
        groundPlane.transform.SetParent(groundParent);
        groundPlane.transform.position = Vector3.zero;

        // plane default size = 10x10 
        groundPlane.transform.localScale =
            new Vector3(groundDimensions.x / 10f, 1f, groundDimensions.y / 10f);

        groundPlane.GetComponent<Renderer>().sharedMaterial = groundMaterial;
    }

    void CreatePyramid()
    {
        // clamp the base size 
        int baseSize = Mathf.Clamp(pyramidBaseSize, 3, 10);

        // location of pyramid in the scene
        Vector3 pyramidCenter = new Vector3(6f, 0f, 2f);

        var shader = Shader.Find("Universal Render Pipeline/Lit");

        // create a different material for each level 
        Material[] levelMaterials = new Material[baseSize];
        
        for (int level = 0; level < baseSize; level++)
        {
            float t = Mathf.InverseLerp(0, baseSize - 1, level);
            levelMaterials[level] = new Material(shader);
            levelMaterials[level].color = Color.HSVToRGB(t, 0.55f, 0.95f);
        }

        // step = how far apart cube centers are 
        float step = cubeSize + cubeSpacing;

        // build the pyramid 
        for (int level = 0; level < baseSize; level++)
        {
            int blocksPerSide = baseSize - level;

            // stack levels on top of each other
            float yPosition = (cubeSize * 0.5f) + level * step;

            // calculate total width of layer
            float totalWidth = blocksPerSide * step;
            float halfWidth = totalWidth * 0.5f;

            // start position for the grid 
            Vector3 startPosition = new Vector3(
                pyramidCenter.x - halfWidth + (cubeSize * 0.5f),
                pyramidCenter.y + yPosition,
                pyramidCenter.z - halfWidth + (cubeSize * 0.5f)
            );

            // parent object for the level 
            Transform levelParent = new GameObject("Level_" + (level + 1)).transform;
            levelParent.SetParent(pyramidParent);

            // build the level 
            for (int x = 0; x < blocksPerSide; x++)
            {
                for (int z = 0; z < blocksPerSide; z++)
                {
                    GameObject cubeBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cubeBlock.name = "Block_" + level + "_" + x + "_" + z;

                    cubeBlock.transform.SetParent(levelParent);

                    // keep the cube size the same
                    cubeBlock.transform.localScale = Vector3.one * cubeSize;

                    // add spacing between cubes and position them in a grid
                    cubeBlock.transform.position = startPosition + new Vector3(x * step, 0f, z * step);

                    cubeBlock.GetComponent<Renderer>().sharedMaterial = levelMaterials[level];
                }
            }
        }
    }

    void CreateForest()
    {
        // store positions 
        List<Vector3> treePositions = new List<Vector3>();
        int attempts = 0;
        int maxAttempts = numberOfTrees * 50;

        // keep placing trees until there is the desired number 
        while (treePositions.Count < numberOfTrees && attempts < maxAttempts)
        {
            attempts++;

            float x = Random.Range(-forestAreaSize.x * 0.5f, forestAreaSize.x * 0.5f);
            float z = Random.Range(-forestAreaSize.y * 0.5f, forestAreaSize.y * 0.5f);

            Vector3 randomPosition = forestCenterPosition + new Vector3(x, 0f, z);

            bool positionIsValid = true;

            // check spacing 
            for (int i = 0; i < treePositions.Count; i++)
            {
                if (Vector3.Distance(randomPosition, treePositions[i]) < minimumTreeDistance)
                {
                    positionIsValid = false;
                    break;
                }
            }

            if (!positionIsValid) continue;

            treePositions.Add(randomPosition);
            CreateSingleTree(randomPosition, treePositions.Count);
        }
    }

    void CreateSingleTree(Vector3 position, int index)
    {
        // parent object for the tree
        Transform treeParent = new GameObject("Tree_" + index.ToString("00")).transform;
        treeParent.SetParent(forestParent);
        treeParent.position = position;

        // random rotation 
        treeParent.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        // random sizes 
        float trunkHeight = Random.Range(1.2f, 2.0f);
        float trunkWidth = Random.Range(0.25f, 0.4f);
        float leafSize = Random.Range(0.7f, 1.2f);

        // trunk
        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(treeParent);
        trunk.transform.localScale = new Vector3(trunkWidth, trunkHeight * 0.5f, trunkWidth);
        trunk.transform.localPosition = new Vector3(0f, trunkHeight * 0.5f, 0f);
        trunk.GetComponent<Renderer>().sharedMaterial = trunkMaterial;

        // leaves
        GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaves.name = "Leaves";
        leaves.transform.SetParent(treeParent);
        leaves.transform.localScale = Vector3.one * leafSize * 2f;
        leaves.transform.localPosition = new Vector3(0f, trunkHeight + leafSize * 0.6f, 0f);
        leaves.GetComponent<Renderer>().sharedMaterial = leavesMaterial;
    }

    void CreateCelestialObject()
    {
        // sphere that rotates and orbits
        var shader = Shader.Find("Universal Render Pipeline/Lit");

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "CelestialSphere";
        sphere.transform.SetParent(celestialParent);
        sphere.transform.localScale = Vector3.one * 1.5f;

        // simple light color
        Material sphereMaterial = new Material(shader);
        sphereMaterial.color = new Color(0.95f, 0.95f, 1f);
        sphere.GetComponent<Renderer>().sharedMaterial = sphereMaterial;

        celestialSphere = sphere.transform;
    }

    void UpdateDayNightCycle()
    {
        // if there is no sphere or directional light, skip 
        if (!celestialSphere) 
        {
            return;
        }

        float angle = Time.time * dayNightSpeed * Mathf.PI * 2f;

        // move sphere in a circular orbit
        celestialSphere.position = new Vector3(
            Mathf.Cos(angle) * orbitDistance,
            orbitHeight,
            Mathf.Sin(angle) * orbitDistance
        );

        // spin the sphere
        celestialSphere.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);

        // value between 0 and 1 for day/night blending
        float dayFactor = (Mathf.Sin(angle) + 1f) * 0.5f;

        // change light intensity between day and night
        if (directionalLight)
        {
            directionalLight.intensity =
                Mathf.Lerp(nighttimeLightIntensity, daytimeLightIntensity, dayFactor);
        }
    }
}
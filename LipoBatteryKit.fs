FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");

// Flat LiPo pouch batteries (such as the LP503035) with editable height, width and length.
//
// The selected point is the center of the bottom face. Width runs along X, length along Y and height
// along +Z. The taped end is at +Y, and is included in the length.

// Proportions of the cell. These are for appearance and do not change the overall size.
const CELL_EDGE_RADIUS = 0.3; // fraction of the height
const TAPE_LENGTH = 0.15; // fraction of the battery length
const TAPE_MAX_LENGTH = 4; // mm
const TAPE_INSET = 0.1; // mm that the taped end is smaller than the cell on each side

const CELL_COLOR = color(0.78, 0.79, 0.81); // silver pouch
const TAPE_COLOR = color(0.9, 0.55, 0.08); // orange polyimide tape

const LIPO_HEIGHT_BOUNDS = { (millimeter) : [1.5, 5, 50] } as LengthBoundSpec;
const LIPO_WIDTH_BOUNDS = { (millimeter) : [8, 30, 300] } as LengthBoundSpec;
const LIPO_LENGTH_BOUNDS = { (millimeter) : [10, 35, 500] } as LengthBoundSpec;
// Gap added on every side of the battery. LiPo cells swell with age, so avoid a tight fit.
const LIPO_POCKET_CLEARANCE_BOUNDS = { (millimeter) : [0, 0.5, 10] } as LengthBoundSpec;
// Extra pocket length at the taped end, so the wires can bend.
const LIPO_WIRE_SPACE_BOUNDS = { (millimeter) : [0, 3, 100] } as LengthBoundSpec;

annotation { "Feature Type Name" : "LiPo battery kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates a flat LiPo battery with editable height, width and length, with an optional pocket." }
export const lipoBatteryKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Height (H)" }
        isLength(definition.height, LIPO_HEIGHT_BOUNDS);

        annotation { "Name" : "Width (W)" }
        isLength(definition.width, LIPO_WIDTH_BOUNDS);

        annotation { "Name" : "Length (L)" }
        isLength(definition.length, LIPO_LENGTH_BOUNDS);

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        annotation { "Name" : "Cut battery pocket", "Default" : false }
        definition.cutPocket is boolean;

        if (definition.cutPocket)
        {
            annotation { "Group Name" : "Battery pocket", "Driving Parameter" : "cutPocket", "Collapsed By Default" : false }
            {
                annotation { "Name" : "Parts to cut",
                            "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                definition.pocketTargets is Query;

                annotation { "Name" : "Clearance per side" }
                isLength(definition.pocketClearance, LIPO_POCKET_CLEARANCE_BOUNDS);

                annotation { "Name" : "Extra space for wires" }
                isLength(definition.wireSpace, LIPO_WIRE_SPACE_BOUNDS);
            }
        }
    }
    {
        if (definition.cutPocket && isQueryEmpty(context, definition.pocketTargets))
        {
            throw regenError("Select the parts to cut the battery pocket in.", ["pocketTargets"]);
        }
        const locations = getLipoLocations(context, definition.locations, definition.flip);
        const name = getLipoName(definition);
        var pocketTools = [];

        for (var i = 0; i < size(locations); i += 1)
        {
            const batteryId = id + ("location" ~ i);
            buildLipoBattery(context, batteryId, definition, name, locations[i]);

            if (definition.cutPocket)
            {
                buildLipoPocketTool(context, batteryId + "pocketTool", definition, locations[i]);
                pocketTools = append(pocketTools, qCreatedBy(batteryId + "pocketTool", EntityType.BODY));
            }
        }

        if (definition.cutPocket)
        {
            cutLipoPockets(context, id, qUnion(pocketTools), definition.pocketTargets);
        }

        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : name });
    }, { "cutPocket" : false });

// Names the battery by its size, such as "LiPo 5 x 30 x 35" for a 503035 cell.
function getLipoName(definition is map) returns string
{
    return "LiPo " ~ roundToPrecision(definition.height / millimeter, 2) ~
        " x " ~ roundToPrecision(definition.width / millimeter, 2) ~
        " x " ~ roundToPrecision(definition.length / millimeter, 2);
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getLipoLocations(context is Context, selection is Query, flip is boolean) returns array
{
    var locations = [];
    for (var entity in evaluateQuery(context, selection))
    {
        var cSys;
        if (isQueryEmpty(context, qBodyType(entity, BodyType.MATE_CONNECTOR)))
        {
            const sketchPlane = evOwnerSketchPlane(context, { "entity" : entity });
            const point = evVertexPoint(context, { "vertex" : entity });
            cSys = coordSystem(point, sketchPlane.x, sketchPlane.normal);
        }
        else
        {
            cSys = evMateConnector(context, { "mateConnector" : entity });
        }
        locations = append(locations, cSys);
    }

    if (size(locations) == 0)
    {
        locations = [WORLD_COORD_SYSTEM];
    }

    if (flip)
    {
        for (var i = 0; i < size(locations); i += 1)
        {
            locations[i] = coordSystem(locations[i].origin, locations[i].xAxis, -locations[i].zAxis);
        }
    }
    return locations;
}

// Builds one battery at the world origin, then moves it into place.
function buildLipoBattery(context is Context, id is Id, definition is map, name is string, cSys is CoordSystem)
{
    const halfWidth = definition.width / 2;
    const halfLength = definition.length / 2;
    const height = definition.height;
    const inset = TAPE_INSET * millimeter;
    const tapeStart = halfLength - min(definition.length * TAPE_LENGTH, TAPE_MAX_LENGTH * millimeter);

    buildRoundedBlock(context, id + "cell",
        vector(-halfWidth, -halfLength, 0 * millimeter),
        vector(halfWidth, tapeStart, height));
    buildRoundedBlock(context, id + "tape",
        vector(-halfWidth + inset, tapeStart, inset),
        vector(halfWidth - inset, halfLength, height - inset));

    // Join both ends into one solid. The taped end keeps its color through its faces.
    const body = qBodyType(qUnion([qCreatedBy(id + "cell", EntityType.BODY), qCreatedBy(id + "tape", EntityType.BODY)]),
        BodyType.SOLID);
    opBoolean(context, id + "join", { "tools" : body, "operationType" : BooleanOperationType.UNION });
    opTransform(context, id + "place", { "bodies" : body, "transform" : toWorld(cSys) });

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("LiPo cell", 2 * gram / centimeter ^ 3) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : CELL_COLOR });
    setProperty(context, { "entities" : qCreatedBy(id + "tape", EntityType.FACE),
                "propertyType" : PropertyType.APPEARANCE, "value" : TAPE_COLOR });
}

// Builds a block with rounded edges along its length (Y).
function buildRoundedBlock(context is Context, id is Id, corner1 is Vector, corner2 is Vector)
{
    const radius = min(corner2[2] - corner1[2], corner2[0] - corner1[0]) * CELL_EDGE_RADIUS;
    fCuboid(context, id + "block", { "corner1" : corner1, "corner2" : corner2 });
    opFillet(context, id + "round", {
                "entities" : qParallelEdges(qCreatedBy(id + "block", EntityType.EDGE), Y_DIRECTION),
                "radius" : radius
            });
}

// Builds the block that will be subtracted for one battery pocket.
function buildLipoPocketTool(context is Context, id is Id, definition is map, cSys is CoordSystem)
{
    const gap = definition.pocketClearance;
    const halfWidth = definition.width / 2 + gap;
    const halfLength = definition.length / 2 + gap;

    fCuboid(context, id + "block", {
                "corner1" : vector(-halfWidth, -halfLength, -gap),
                "corner2" : vector(halfWidth, halfLength + definition.wireSpace, definition.height + gap)
            });
    opTransform(context, id + "place", {
                "bodies" : qCreatedBy(id + "block", EntityType.BODY),
                "transform" : toWorld(cSys)
            });
}

// Subtracts all the pocket blocks, and warns if they missed the selected parts.
function cutLipoPockets(context is Context, id is Id, tools is Query, targets is Query)
{
    const volumeBefore = evVolume(context, { "entities" : targets });
    opBoolean(context, id + "pocketCut", {
                "tools" : tools,
                "targets" : targets,
                "operationType" : BooleanOperationType.SUBTRACTION
            });
    const volumeAfter = evVolume(context, { "entities" : targets });
    if (volumeBefore - volumeAfter < 0.01 * millimeter ^ 3)
    {
        reportFeatureWarning(context, id, "No material was removed. Try flipping the direction or check the selected parts.");
    }
}

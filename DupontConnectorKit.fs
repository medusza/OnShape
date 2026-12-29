FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");

// Dupont style connectors with 2.54 mm pitch: black 1xN housings and the crimp terminals inside them.
//
// The selected point is the center of the mating face. The pins run along X, the latch windows face +Y
// and the housing runs towards +Z. Terminals use the same point, so they line up with a housing placed there.

export enum DupontItem
{
    annotation { "Name" : "Housing" }
    HOUSING,
    annotation { "Name" : "Terminal" }
    TERMINAL,
    annotation { "Name" : "Full set" }
    SET
}

export enum DupontTerminal
{
    annotation { "Name" : "Female (socket)" }
    FEMALE,
    annotation { "Name" : "Male (pin)" }
    MALE
}

export enum DupontHousingTerminals
{
    annotation { "Name" : "Empty" }
    NONE,
    annotation { "Name" : "Female" }
    FEMALE,
    annotation { "Name" : "Male" }
    MALE
}

// Housing dimensions in millimeters. Z is measured from the mating face.
const PITCH = 2.54;
const HOUSING_LENGTH = 14;
const HOUSING_THICKNESS = 2.54;
const FRONT_WALL = 0.7; // thickness of the wall at the mating face
const FRONT_OPENING = 1; // square hole for the pin
const CAVITY = 2; // square hole for the terminal
const WINDOW_WIDTH = 1.7;
const WINDOW_START = 4;
const WINDOW_END = 9.2;
const LATCH_WIDTH = 1.1; // tongue inside the window that holds the terminal
const LATCH_TIP = 5.3;

// Terminal dimensions in millimeters. These are simplified, and fit inside the housing above.
const SHEET = 0.25; // metal thickness
const BOX_HALF = 0.9; // half the outside width of the terminal box
const BOX_START = 0.8;
const BOX_END = 5.2; // just in front of the latch
const PIN_HALF = 0.32; // half of a 0.64 mm square pin
const PIN_CHAMFER = 0.15;
const TERMINAL_END = 12.2;

const DUPONT_SET_PINS = 6; // the full set has housings from 1 pin up to this many
const DUPONT_SET_GAP = 5; // mm between items in the full set

const HOUSING_COLOR = color(0.13, 0.13, 0.14);
const TERMINAL_COLOR = color(0.8, 0.79, 0.74);

const DUPONT_PIN_COUNT_BOUNDS = { (unitless) : [1, 4, 40] } as IntegerBoundSpec;
// Length of a male pin outside the housing.
const DUPONT_PIN_LENGTH_BOUNDS = { (millimeter) : [1, 6.5, 30] } as LengthBoundSpec;
// Gap added on every side of the housing. The best value depends on the printer.
const DUPONT_HOLE_CLEARANCE_BOUNDS = { (millimeter) : [0, 0.15, 5] } as LengthBoundSpec;
// Extra hole depth past the wire end of the housing.
const DUPONT_HOLE_EXTRA_DEPTH_BOUNDS = { (millimeter) : [0, 0, 500] } as LengthBoundSpec;

annotation { "Feature Type Name" : "Dupont connector kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates 2.54 mm Dupont housings and crimp terminals, with optional mounting holes." }
export const dupontConnectorKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Item", "UIHint" : UIHint.HORIZONTAL_ENUM }
        definition.item is DupontItem;

        if (definition.item == DupontItem.HOUSING)
        {
            annotation { "Name" : "Number of pins" }
            isInteger(definition.pins, DUPONT_PIN_COUNT_BOUNDS);

            annotation { "Name" : "Terminals inside", "Default" : DupontHousingTerminals.NONE, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.housingTerminals is DupontHousingTerminals;
        }
        else if (definition.item == DupontItem.TERMINAL)
        {
            annotation { "Name" : "Terminal type", "Default" : DupontTerminal.FEMALE, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.terminal is DupontTerminal;
        }

        if (definition.item == DupontItem.SET ||
            (definition.item == DupontItem.HOUSING && definition.housingTerminals == DupontHousingTerminals.MALE) ||
            (definition.item == DupontItem.TERMINAL && definition.terminal == DupontTerminal.MALE))
        {
            annotation { "Name" : "Male pin length" }
            isLength(definition.pinLength, DUPONT_PIN_LENGTH_BOUNDS);
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        if (definition.item == DupontItem.HOUSING)
        {
            annotation { "Name" : "Cut mounting holes", "Default" : false }
            definition.cutHoles is boolean;

            if (definition.cutHoles)
            {
                annotation { "Group Name" : "Mounting holes", "Driving Parameter" : "cutHoles", "Collapsed By Default" : false }
                {
                    annotation { "Name" : "Parts to cut",
                                "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                    definition.holeTargets is Query;

                    annotation { "Name" : "Clearance per side" }
                    isLength(definition.holeClearance, DUPONT_HOLE_CLEARANCE_BOUNDS);

                    annotation { "Name" : "Extra depth" }
                    isLength(definition.holeExtraDepth, DUPONT_HOLE_EXTRA_DEPTH_BOUNDS);
                }
            }
        }
    }
    {
        const cutHoles = definition.item == DupontItem.HOUSING && definition.cutHoles;
        if (cutHoles && isQueryEmpty(context, definition.holeTargets))
        {
            throw regenError("Select the parts to cut mounting holes in.", ["holeTargets"]);
        }

        const locations = getDupontLocations(context, definition.locations, definition.flip);
        const items = getDupontList(definition);
        var holeTools = [];

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(items); j += 1)
            {
                const itemId = id + ("location" ~ i) + ("item" ~ j);
                buildDupontItem(context, itemId, items[j], locations[i], definition.pinLength);

                if (cutHoles)
                {
                    buildDupontHoleTool(context, itemId + "holeTool", locations[i], items[j].pins,
                        definition.holeClearance, definition.holeExtraDepth);
                    holeTools = append(holeTools, qCreatedBy(itemId + "holeTool", EntityType.BODY));
                }
            }
        }

        if (cutHoles)
        {
            cutDupontHoles(context, id, qUnion(holeTools), definition.holeTargets);
        }

        const itemName = definition.item == DupontItem.SET ? "Dupont connector set" : items[0].name;
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    }, { "cutHoles" : false });

// Returns the list of items to build at each location. "x" is the center of the item in millimeters.
function getDupontList(definition is map) returns array
{
    if (definition.item == DupontItem.HOUSING)
    {
        var terminal = undefined;
        if (definition.housingTerminals == DupontHousingTerminals.FEMALE)
        {
            terminal = DupontTerminal.FEMALE;
        }
        else if (definition.housingTerminals == DupontHousingTerminals.MALE)
        {
            terminal = DupontTerminal.MALE;
        }
        return [makeDupontHousing(definition.pins, terminal, 0)];
    }
    if (definition.item == DupontItem.TERMINAL)
    {
        return [makeDupontTerminal(definition.terminal, 0)];
    }

    // One row: the empty housings, then a female and a male terminal.
    var items = [];
    var left = 0;
    for (var pins = 1; pins <= DUPONT_SET_PINS; pins += 1)
    {
        items = append(items, makeDupontHousing(pins, undefined, left + pins * PITCH / 2));
        left += pins * PITCH + DUPONT_SET_GAP;
    }
    items = append(items, makeDupontTerminal(DupontTerminal.FEMALE, left + PITCH / 2));
    items = append(items, makeDupontTerminal(DupontTerminal.MALE, left + PITCH * 1.5 + DUPONT_SET_GAP));
    return items;
}

function makeDupontHousing(pins is number, terminal, x is number) returns map
{
    return { "housing" : true, "pins" : pins, "terminal" : terminal, "x" : x,
            "name" : "Dupont housing 1x" ~ pins ~ "P" };
}

function makeDupontTerminal(terminal is DupontTerminal, x is number) returns map
{
    return { "housing" : false, "pins" : 1, "terminal" : terminal, "x" : x, "name" : getTerminalName(terminal) };
}

function getTerminalName(terminal is DupontTerminal) returns string
{
    return terminal == DupontTerminal.MALE ? "Dupont male terminal" : "Dupont female terminal";
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getDupontLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Builds one item with its first pin at the world origin, then centers it and moves it into place.
function buildDupontItem(context is Context, id is Id, item is map, cSys is CoordSystem, pinLength)
{
    var bodies = [];

    if (item.housing)
    {
        buildDupontHousing(context, id + "housing", item.pins);
        const housing = qBodyType(qCreatedBy(id + "housing", EntityType.BODY), BodyType.SOLID);
        setDupontProperties(context, housing, item.name, HOUSING_COLOR,
            material("Nylon", 1.14 * gram / centimeter ^ 3));
        bodies = append(bodies, housing);
    }

    if (item.terminal != undefined)
    {
        if (item.terminal == DupontTerminal.MALE)
        {
            buildMaleTerminal(context, id + "terminal", pinLength);
        }
        else
        {
            buildFemaleTerminal(context, id + "terminal");
        }
        var terminals = qBodyType(qCreatedBy(id + "terminal", EntityType.BODY), BodyType.SOLID);

        if (item.pins > 1)
        {
            var transforms = [];
            var names = [];
            for (var i = 1; i < item.pins; i += 1)
            {
                transforms = append(transforms, transform(vector(i * PITCH, 0, 0) * millimeter));
                names = append(names, "pin" ~ i);
            }
            opPattern(context, id + "pattern", {
                        "entities" : terminals,
                        "transforms" : transforms,
                        "instanceNames" : names
                    });
            terminals = qUnion([terminals, qCreatedBy(id + "pattern", EntityType.BODY)]);
        }
        setDupontProperties(context, terminals, getTerminalName(item.terminal), TERMINAL_COLOR,
            material("Tin plated brass", 8.5 * gram / centimeter ^ 3));
        bodies = append(bodies, terminals);
    }

    const offset = vector(item.x - (item.pins - 1) * PITCH / 2, 0, 0) * millimeter;
    opTransform(context, id + "place", {
                "bodies" : qUnion(bodies),
                "transform" : toWorld(cSys) * transform(offset)
            });
}

function setDupontProperties(context is Context, bodies is Query, name is string, appearance is Color, partMaterial is Material)
{
    setProperty(context, { "entities" : bodies, "propertyType" : PropertyType.NAME, "value" : name });
    setProperty(context, { "entities" : bodies, "propertyType" : PropertyType.APPEARANCE, "value" : appearance });
    setProperty(context, { "entities" : bodies, "propertyType" : PropertyType.MATERIAL, "value" : partMaterial });
}

// Builds a housing with a pin hole, a terminal cavity and a latch window for each pin.
function buildDupontHousing(context is Context, id is Id, pins is number)
{
    const halfThickness = HOUSING_THICKNESS / 2;
    buildBox(context, id + "block",
        [-PITCH / 2, -halfThickness, 0],
        [(pins - 0.5) * PITCH, halfThickness, HOUSING_LENGTH]);

    // The cutters run past the outside of the housing, and into the cavity.
    cutSquareHoles(context, id + "front", id + "block", pins, FRONT_OPENING / 2, -0.5, FRONT_WALL + 0.3);
    cutSquareHoles(context, id + "cavity", id + "block", pins, CAVITY / 2, FRONT_WALL, HOUSING_LENGTH + 0.5);
    cutLatchWindows(context, id + "window", id + "block", pins);
}

// Cuts a row of square holes between two heights.
function cutSquareHoles(context is Context, id is Id, targetId is Id, pins is number, half is number,
    startZ is number, endZ is number)
{
    const holes = newSketchOnPlane(context, id + "sketch", {
                "sketchPlane" : plane(vector(0, 0, startZ) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    for (var i = 0; i < pins; i += 1)
    {
        skRectangle(holes, "hole" ~ i, {
                    "firstCorner" : vector(i * PITCH - half, -half) * millimeter,
                    "secondCorner" : vector(i * PITCH + half, half) * millimeter
                });
    }
    skSolve(holes);
    extrudeAndCut(context, id, targetId, Z_DIRECTION, endZ - startZ);
}

// Cuts U shaped windows on the +Y side, leaving a latch tongue in each one.
function cutLatchWindows(context is Context, id is Id, targetId is Id, pins is number)
{
    const outsideY = HOUSING_THICKNESS / 2 + 0.5;
    const insideY = CAVITY / 2 - 0.1;
    const windowHalf = WINDOW_WIDTH / 2;
    const latchHalf = LATCH_WIDTH / 2;

    // Sketch X = world X, sketch Y = world Z.
    const windows = newSketchOnPlane(context, id + "sketch", {
                "sketchPlane" : plane(vector(0, outsideY, 0) * millimeter, -Y_DIRECTION, X_DIRECTION)
            });
    for (var i = 0; i < pins; i += 1)
    {
        const x = i * PITCH;
        skPolyline(windows, "window" ~ i, {
                    "points" : [
                            vector(x - windowHalf, WINDOW_START) * millimeter,
                            vector(x + windowHalf, WINDOW_START) * millimeter,
                            vector(x + windowHalf, WINDOW_END) * millimeter,
                            vector(x + latchHalf, WINDOW_END) * millimeter,
                            vector(x + latchHalf, LATCH_TIP) * millimeter,
                            vector(x - latchHalf, LATCH_TIP) * millimeter,
                            vector(x - latchHalf, WINDOW_END) * millimeter,
                            vector(x - windowHalf, WINDOW_END) * millimeter,
                            vector(x - windowHalf, WINDOW_START) * millimeter
                        ]
                });
    }
    skSolve(windows);
    extrudeAndCut(context, id, targetId, -Y_DIRECTION, outsideY - insideY);
}

// Extrudes the sketch at id + "sketch" and subtracts it from the target. Depth is in millimeters.
function extrudeAndCut(context is Context, id is Id, targetId is Id, direction is Vector, depth is number)
{
    opExtrude(context, id + "tool", {
                "entities" : qSketchRegion(id + "sketch"),
                "direction" : direction,
                "endBound" : BoundingType.BLIND,
                "endDepth" : depth * millimeter
            });
    opBoolean(context, id + "cut", {
                "tools" : qCreatedBy(id + "tool", EntityType.BODY),
                "targets" : qCreatedBy(targetId, EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
    opDeleteBodies(context, id + "cleanUp", { "entities" : qCreatedBy(id + "sketch", EntityType.BODY) });
}

// Builds a socket: a square tube with a contact spring, followed by the crimp barrels.
function buildFemaleTerminal(context is Context, id is Id)
{
    const inside = BOX_HALF - SHEET;
    buildBox(context, id + "box", [-BOX_HALF, -BOX_HALF, BOX_START], [BOX_HALF, BOX_HALF, BOX_END]);
    buildBox(context, id + "bore", [-inside, -inside, BOX_START - 0.5], [inside, inside, BOX_END + 0.5]);
    buildBox(context, id + "opening", [-0.45, 0, BOX_START + 0.8], [0.45, BOX_HALF + 0.5, BOX_END - 0.8]);
    opBoolean(context, id + "hollow", {
                "tools" : qUnion([qCreatedBy(id + "bore", EntityType.BODY), qCreatedBy(id + "opening", EntityType.BODY)]),
                "targets" : qCreatedBy(id + "box", EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });

    // The spring reaches the side of a 0.64 mm pin.
    buildBox(context, id + "spring", [-0.4, -BOX_HALF + SHEET / 2, BOX_START + 0.7], [0.4, -PIN_HALF, BOX_END - 0.9]);
    buildCrimpBarrels(context, id);
    joinTerminal(context, id, [id + "box", id + "spring"]);
}

// Builds a pin with a stepped body, followed by the crimp barrels.
function buildMaleTerminal(context is Context, id is Id, pinLength is ValueWithUnits)
{
    const tip = -pinLength / millimeter;
    buildBox(context, id + "pin", [-PIN_HALF, -PIN_HALF, tip], [PIN_HALF, PIN_HALF, BOX_START + 0.5]);
    opChamfer(context, id + "tip", {
                "entities" : qCoincidesWithPlane(qCreatedBy(id + "pin", EntityType.EDGE),
                    plane(vector(0, 0, tip) * millimeter, Z_DIRECTION)),
                "chamferType" : ChamferType.EQUAL_OFFSETS,
                "width" : PIN_CHAMFER * millimeter
            });
    buildBox(context, id + "neck", [-0.5, -0.5, BOX_START], [0.5, 0.5, 2.5]);
    buildBox(context, id + "box", [-BOX_HALF, -BOX_HALF, 2.2], [BOX_HALF, BOX_HALF, BOX_END]);
    buildCrimpBarrels(context, id);
    joinTerminal(context, id, [id + "pin", id + "neck", id + "box"]);
}

// Builds the floor strip and the two open U shaped barrels that grip the wire.
function buildCrimpBarrels(context is Context, id is Id)
{
    buildBox(context, id + "floor", [-0.5, -BOX_HALF, BOX_END - 0.5], [0.5, -BOX_HALF + SHEET, TERMINAL_END]);
    buildBarrel(context, id + "wireBarrel", 0.7, 0.3, 5.7, 8.5); // grips the bare wire
    buildBarrel(context, id + "sleeveBarrel", 0.9, 0.8, 9.3, TERMINAL_END); // grips the insulation
}

function buildBarrel(context is Context, id is Id, half is number, top is number, startZ is number, endZ is number)
{
    const bottom = -BOX_HALF;
    const profile = newSketchOnPlane(context, id + "sketch", {
                "sketchPlane" : plane(vector(0, 0, startZ) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    skPolyline(profile, "outline", {
                "points" : [
                        vector(-half, bottom) * millimeter,
                        vector(half, bottom) * millimeter,
                        vector(half, top) * millimeter,
                        vector(half - SHEET, top) * millimeter,
                        vector(half - SHEET, bottom + SHEET) * millimeter,
                        vector(SHEET - half, bottom + SHEET) * millimeter,
                        vector(SHEET - half, top) * millimeter,
                        vector(-half, top) * millimeter,
                        vector(-half, bottom) * millimeter
                    ]
            });
    skSolve(profile);
    opExtrude(context, id + "extrude", {
                "entities" : qSketchRegion(id + "sketch"),
                "direction" : Z_DIRECTION,
                "endBound" : BoundingType.BLIND,
                "endDepth" : (endZ - startZ) * millimeter
            });
    opDeleteBodies(context, id + "cleanUp", { "entities" : qCreatedBy(id + "sketch", EntityType.BODY) });
}

// Joins the given pieces and the crimp barrels into one solid.
function joinTerminal(context is Context, id is Id, pieceIds is array)
{
    var pieces = [];
    for (var pieceId in concatenateArrays([pieceIds, [id + "floor", id + "wireBarrel", id + "sleeveBarrel"]]))
    {
        pieces = append(pieces, qCreatedBy(pieceId, EntityType.BODY));
    }
    opBoolean(context, id + "join", {
                "tools" : qBodyType(qUnion(pieces), BodyType.SOLID),
                "operationType" : BooleanOperationType.UNION
            });
}

// Builds a box between two corners given in millimeters.
function buildBox(context is Context, id is Id, corner1 is array, corner2 is array)
{
    fCuboid(context, id, {
                "corner1" : vector(corner1) * millimeter,
                "corner2" : vector(corner2) * millimeter
            });
}

// Builds the block that will be subtracted for one mounting hole.
function buildDupontHoleTool(context is Context, id is Id, cSys is CoordSystem, pins is number,
    clearance is ValueWithUnits, extraDepth is ValueWithUnits)
{
    const halfWidth = pins * PITCH / 2 * millimeter + clearance;
    const halfThickness = HOUSING_THICKNESS / 2 * millimeter + clearance;
    fCuboid(context, id + "block", {
                "corner1" : vector(-halfWidth, -halfThickness, 0 * millimeter),
                "corner2" : vector(halfWidth, halfThickness, HOUSING_LENGTH * millimeter + extraDepth)
            });
    opTransform(context, id + "place", {
                "bodies" : qCreatedBy(id + "block", EntityType.BODY),
                "transform" : toWorld(cSys)
            });
}

// Subtracts all the mounting hole blocks, and warns if they missed the selected parts.
function cutDupontHoles(context is Context, id is Id, tools is Query, targets is Query)
{
    const volumeBefore = evVolume(context, { "entities" : targets });
    opBoolean(context, id + "holeCut", {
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

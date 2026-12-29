FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");

// Small push buttons for circuit boards: 6x6 and 12x12 mm tactile buttons, and 7x7 mm square buttons.
//
// The selected point is the center of the button on the surface of the board. The button faces +Z and the
// legs go down through the board. Heights are measured from the board to the top of the button.

export enum PushButtonType
{
    annotation { "Name" : "6 x 6 tactile" }
    T6,
    annotation { "Name" : "12 x 12 tactile" }
    T12,
    annotation { "Name" : "7 x 7 square" }
    S7,
    annotation { "Name" : "Full set" }
    SET
}

export enum PushButtonHeight6
{
    annotation { "Name" : "4.3 mm" }
    H4_3,
    annotation { "Name" : "5 mm" }
    H5,
    annotation { "Name" : "6 mm" }
    H6,
    annotation { "Name" : "7 mm" }
    H7,
    annotation { "Name" : "8 mm" }
    H8,
    annotation { "Name" : "9 mm" }
    H9,
    annotation { "Name" : "10 mm" }
    H10,
    annotation { "Name" : "11 mm" }
    H11,
    annotation { "Name" : "12 mm" }
    H12,
    annotation { "Name" : "13 mm" }
    H13,
    annotation { "Name" : "Custom" }
    CUSTOM
}

export enum PushButtonHeight12
{
    annotation { "Name" : "4.3 mm" }
    H4_3,
    annotation { "Name" : "5 mm" }
    H5,
    annotation { "Name" : "6 mm" }
    H6,
    annotation { "Name" : "8 mm" }
    H8,
    annotation { "Name" : "9 mm" }
    H9,
    annotation { "Name" : "10 mm" }
    H10,
    annotation { "Name" : "11 mm" }
    H11,
    annotation { "Name" : "12 mm" }
    H12,
    annotation { "Name" : "13 mm" }
    H13,
    annotation { "Name" : "14 mm" }
    H14,
    annotation { "Name" : "Custom" }
    CUSTOM
}

export enum PushButtonLegs
{
    annotation { "Name" : "4 legs" }
    FOUR,
    annotation { "Name" : "2 legs" }
    TWO
}

export enum PushButtonAction
{
    annotation { "Name" : "Latching" }
    LATCHING,
    annotation { "Name" : "Momentary" }
    MOMENTARY
}

// Heights in millimeters.
const HEIGHTS_6 = {
        PushButtonHeight6.H4_3 : 4.3,
        PushButtonHeight6.H5 : 5,
        PushButtonHeight6.H6 : 6,
        PushButtonHeight6.H7 : 7,
        PushButtonHeight6.H8 : 8,
        PushButtonHeight6.H9 : 9,
        PushButtonHeight6.H10 : 10,
        PushButtonHeight6.H11 : 11,
        PushButtonHeight6.H12 : 12,
        PushButtonHeight6.H13 : 13
    };
const HEIGHTS_12 = {
        PushButtonHeight12.H4_3 : 4.3,
        PushButtonHeight12.H5 : 5,
        PushButtonHeight12.H6 : 6,
        PushButtonHeight12.H8 : 8,
        PushButtonHeight12.H9 : 9,
        PushButtonHeight12.H10 : 10,
        PushButtonHeight12.H11 : 11,
        PushButtonHeight12.H12 : 12,
        PushButtonHeight12.H13 : 13,
        PushButtonHeight12.H14 : 14
    };

// Tactile buttons, in millimeters. Leg spacings are between leg centers.
const TACTILE_6 = { "size" : 6, "button" : 3.5, "legX" : 6.5, "legY" : 4.5, "legWidth" : 0.7, "rivet" : 0.9, "rivetSpacing" : 4.4 };
const TACTILE_12 = { "size" : 12, "button" : 6.8, "legX" : 12.5, "legY" : 5, "legWidth" : 1, "rivet" : 1.6, "rivetSpacing" : 9 };
const TWO_LEG_SPACING = 5;
const TACTILE_CASE_TOP = 3.2; // top of the plastic case
const TACTILE_PLATE_TOP = 3.5; // top of the metal plate
const RIVET_HEIGHT = 0.15;

// Square button, in millimeters.
const SQUARE_SIZE = 7;
const SQUARE_LOWER_TOP = 3; // top of the black part
const SQUARE_CASE_TOP = 7; // top of the white part
const SQUARE_HEIGHT = 12; // top of the button when it is up
const SQUARE_TRAVEL = 1.5; // how far a latching button stays down
const SQUARE_BASE = 4; // width of the wide part of the button
const SQUARE_BASE_TOP = 9;
const SQUARE_STEM = 2.6; // width of the narrow part of the button
const SQUARE_LEG_PITCH = 2;
const SQUARE_ROW_SPACING = 4.5;

const LEG_THICKNESS = 0.3;
const LEG_LENGTH = 3.5; // below the surface of the board

const SET_SPACING = 18; // mm between button centers in the full set

const CASE_COLOR = color(0.13, 0.13, 0.14);
const PLATE_COLOR = color(0.6, 0.61, 0.63);
const LEG_COLOR = color(0.82, 0.82, 0.84);
const SQUARE_UPPER_COLOR = color(0.94, 0.94, 0.94);
const SQUARE_BUTTON_COLOR = color(0.08, 0.5, 0.88);

const CUSTOM_HEIGHT_BOUNDS = { (millimeter) : [4, 9.5, 50] } as LengthBoundSpec;
// Gap around the button on every side. The best value depends on the printer.
const BUTTON_HOLE_CLEARANCE_BOUNDS = { (millimeter) : [0, 0.3, 5] } as LengthBoundSpec;
// How far the hole continues above the top of the button.
const BUTTON_HOLE_EXTRA_BOUNDS = { (millimeter) : [0, 5, 500] } as LengthBoundSpec;

annotation { "Feature Type Name" : "Push button kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates 6x6, 12x12 and 7x7 mm push buttons, with optional holes in a case or lid." }
export const pushButtonKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Type" }
        definition.buttonType is PushButtonType;

        if (definition.buttonType == PushButtonType.T6)
        {
            annotation { "Name" : "Height", "Default" : PushButtonHeight6.H5 }
            definition.height6 is PushButtonHeight6;

            if (definition.height6 == PushButtonHeight6.CUSTOM)
            {
                annotation { "Name" : "Custom height" }
                isLength(definition.customHeight6, CUSTOM_HEIGHT_BOUNDS);
            }

            annotation { "Name" : "Legs", "Default" : PushButtonLegs.FOUR, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.legs is PushButtonLegs;
        }
        else if (definition.buttonType == PushButtonType.T12)
        {
            annotation { "Name" : "Height", "Default" : PushButtonHeight12.H5 }
            definition.height12 is PushButtonHeight12;

            if (definition.height12 == PushButtonHeight12.CUSTOM)
            {
                annotation { "Name" : "Custom height" }
                isLength(definition.customHeight12, CUSTOM_HEIGHT_BOUNDS);
            }
        }
        else if (definition.buttonType == PushButtonType.S7)
        {
            annotation { "Name" : "Action", "Default" : PushButtonAction.LATCHING, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.action is PushButtonAction;

            if (definition.action == PushButtonAction.LATCHING)
            {
                annotation { "Name" : "Show pressed", "Default" : false }
                definition.pressed is boolean;
            }
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        if (definition.buttonType != PushButtonType.SET)
        {
            annotation { "Name" : "Cut button holes", "Default" : false }
            definition.cutHoles is boolean;

            if (definition.cutHoles)
            {
                annotation { "Group Name" : "Button holes", "Driving Parameter" : "cutHoles", "Collapsed By Default" : false }
                {
                    annotation { "Name" : "Parts to cut",
                                "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                    definition.holeTargets is Query;

                    annotation { "Name" : "Clearance per side" }
                    isLength(definition.holeClearance, BUTTON_HOLE_CLEARANCE_BOUNDS);

                    annotation { "Name" : "Extra height above button" }
                    isLength(definition.holeExtra, BUTTON_HOLE_EXTRA_BOUNDS);

                    annotation { "Name" : "Also make room for the case", "Default" : false }
                    definition.clearCase is boolean;
                }
            }
        }
    }
    {
        const cutHoles = definition.buttonType != PushButtonType.SET && definition.cutHoles;
        if (cutHoles && isQueryEmpty(context, definition.holeTargets))
        {
            throw regenError("Select the parts to cut button holes in.", ["holeTargets"]);
        }

        const locations = getPushButtonLocations(context, definition.locations, definition.flip);
        const buttons = getPushButtonList(definition);
        var holeTools = [];

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(buttons); j += 1)
            {
                const button = buttons[j];
                const buttonId = id + ("location" ~ i) + ("button" ~ j);
                const placement = toWorld(locations[i]) * transform(vector(button.x, button.y, 0) * millimeter);
                buildPushButton(context, buttonId, button, placement);

                if (cutHoles)
                {
                    buildPushButtonHoleTool(context, buttonId + "holeTool", button, placement, definition);
                    holeTools = append(holeTools, qCreatedBy(buttonId + "holeTool", EntityType.BODY));
                }
            }
        }

        if (cutHoles)
        {
            cutPushButtonHoles(context, id, qUnion(holeTools), definition.holeTargets);
        }

        const itemName = definition.buttonType == PushButtonType.SET ? "Push button set" : buttons[0].name;
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    }, { "pressed" : false, "cutHoles" : false, "clearCase" : false });

// Returns the buttons to build at each location.
function getPushButtonList(definition is map) returns array
{
    if (definition.buttonType == PushButtonType.T6)
    {
        const height = definition.height6 == PushButtonHeight6.CUSTOM ?
            roundToPrecision(definition.customHeight6 / millimeter, 3) : HEIGHTS_6[definition.height6];
        return [makeTactileButton(TACTILE_6, height, definition.legs == PushButtonLegs.TWO)];
    }
    if (definition.buttonType == PushButtonType.T12)
    {
        const height = definition.height12 == PushButtonHeight12.CUSTOM ?
            roundToPrecision(definition.customHeight12 / millimeter, 3) : HEIGHTS_12[definition.height12];
        return [makeTactileButton(TACTILE_12, height, false)];
    }
    if (definition.buttonType == PushButtonType.S7)
    {
        const latching = definition.action == PushButtonAction.LATCHING;
        return [makeSquareButton(latching, latching && definition.pressed)];
    }
    return getPushButtonSet();
}

// All 24 buttons of a common assortment box, in the same four rows.
function getPushButtonSet() returns array
{
    const rows = [
            { "dims" : TACTILE_6, "heights" : [4.3, 5, 6, 7, 8], "last" : makeTactileButton(TACTILE_6, 5, true) },
            { "dims" : TACTILE_6, "heights" : [9, 10, 11, 12, 13], "last" : makeTactileButton(TACTILE_6, 6, true) },
            { "dims" : TACTILE_12, "heights" : [4.3, 5, 6, 8, 9], "last" : makeSquareButton(true, false) },
            { "dims" : TACTILE_12, "heights" : [10, 11, 12, 13, 14], "last" : makeSquareButton(false, false) }
        ];
    var buttons = [];
    for (var row = 0; row < size(rows); row += 1)
    {
        var rowButtons = [];
        for (var height in rows[row].heights)
        {
            rowButtons = append(rowButtons, makeTactileButton(rows[row].dims, height, false));
        }
        rowButtons = append(rowButtons, rows[row].last);

        for (var column = 0; column < size(rowButtons); column += 1)
        {
            var button = rowButtons[column];
            button.x = column * SET_SPACING;
            button.y = -row * SET_SPACING;
            buttons = append(buttons, button);
        }
    }
    return buttons;
}

function makeTactileButton(dims is map, height is number, twoLegs is boolean) returns map
{
    return {
            "square" : false, "dims" : dims, "height" : height, "twoLegs" : twoLegs, "x" : 0, "y" : 0,
            "name" : "Button " ~ dims.size ~ "x" ~ dims.size ~ "x" ~ height ~ (twoLegs ? " 2 legs" : "")
        };
}

function makeSquareButton(latching is boolean, pressed is boolean) returns map
{
    return {
            "square" : true, "drop" : pressed ? SQUARE_TRAVEL : 0, "x" : 0, "y" : 0,
            "name" : "Button 7x7 " ~ (latching ? "latching" : "momentary")
        };
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getPushButtonLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Builds one button at the world origin, joins it into one solid, moves it into place and sets its properties.
function buildPushButton(context is Context, id is Id, button is map, placement is Transform)
{
    // Each piece keeps its own color through its faces. The first one sets the color of the whole part.
    const pieces = button.square ? buildSquarePieces(context, id, button) : buildTactilePieces(context, id, button);

    var bodies = [];
    for (var piece in pieces)
    {
        bodies = append(bodies, qCreatedBy(piece.id, EntityType.BODY));
    }
    const body = qBodyType(qUnion(bodies), BodyType.SOLID);
    opBoolean(context, id + "join", { "tools" : body, "operationType" : BooleanOperationType.UNION });
    opTransform(context, id + "place", { "bodies" : body, "transform" : placement });

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : button.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("Plastic and metal", 1.8 * gram / centimeter ^ 3) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : pieces[0].color });
    for (var i = 1; i < size(pieces); i += 1)
    {
        setProperty(context, { "entities" : qCreatedBy(pieces[i].id, EntityType.FACE),
                    "propertyType" : PropertyType.APPEARANCE, "value" : pieces[i].color });
    }
}

// Builds a black case with a metal plate, four rivets, a round button and the legs.
function buildTactilePieces(context is Context, id is Id, button is map) returns array
{
    const dims = button.dims;
    const half = dims.size / 2;
    buildUprightBlock(context, id + "case", half, 0, TACTILE_CASE_TOP, 0.4);
    buildUprightBlock(context, id + "plate", half - 0.1, TACTILE_CASE_TOP, TACTILE_PLATE_TOP, 0.4);

    const rivetAt = dims.rivetSpacing / 2;
    const corners = [[-1, -1], [1, -1], [1, 1], [-1, 1]];
    for (var i = 0; i < size(corners); i += 1)
    {
        buildUprightCylinder(context, id + "rivets" + ("rivet" ~ i), corners[i][0] * rivetAt, corners[i][1] * rivetAt,
            dims.rivet / 2, TACTILE_PLATE_TOP, TACTILE_PLATE_TOP + RIVET_HEIGHT);
    }

    buildUprightCylinder(context, id + "button" + "cylinder", 0, 0, dims.button / 2, TACTILE_PLATE_TOP, button.height);
    opFillet(context, id + "button" + "edge", {
                "entities" : qCoincidesWithPlane(qCreatedBy(id + "button" + "cylinder", EntityType.EDGE),
                    plane(vector(0, 0, button.height) * millimeter, Z_DIRECTION)),
                "radius" : 0.2 * millimeter
            });

    if (button.twoLegs)
    {
        buildStraightLeg(context, id + "legs" + "leg0", -TWO_LEG_SPACING / 2, 0, dims.legWidth);
        buildStraightLeg(context, id + "legs" + "leg1", TWO_LEG_SPACING / 2, 0, dims.legWidth);
    }
    else
    {
        for (var i = 0; i < size(corners); i += 1)
        {
            buildSideLeg(context, id + "legs" + ("leg" ~ i), corners[i][0], corners[i][1] * dims.legY / 2, dims);
        }
    }

    return [
            { "id" : id + "case", "color" : CASE_COLOR },
            { "id" : id + "plate", "color" : PLATE_COLOR },
            { "id" : id + "rivets", "color" : CASE_COLOR },
            { "id" : id + "button", "color" : CASE_COLOR },
            { "id" : id + "legs", "color" : LEG_COLOR }
        ];
}

// Builds a black and white case with a stepped blue button and six legs.
function buildSquarePieces(context is Context, id is Id, button is map) returns array
{
    const half = SQUARE_SIZE / 2;
    buildUprightBlock(context, id + "lower", half - 0.05, 0, SQUARE_LOWER_TOP, 0.2);
    buildUprightBlock(context, id + "upper", half, SQUARE_LOWER_TOP, SQUARE_CASE_TOP, 0.2);
    buildUprightBlock(context, id + "button" + "base", SQUARE_BASE / 2, SQUARE_CASE_TOP, SQUARE_BASE_TOP - button.drop, 0.2);
    buildUprightBlock(context, id + "button" + "stem", SQUARE_STEM / 2, SQUARE_BASE_TOP - button.drop, SQUARE_HEIGHT - button.drop, 0.2);

    for (var i = 0; i < 6; i += 1)
    {
        const x = (i % 3 - 1) * SQUARE_LEG_PITCH;
        const y = (i < 3 ? -1 : 1) * SQUARE_ROW_SPACING / 2;
        buildStraightLeg(context, id + "legs" + ("leg" ~ i), x, y, 0.5);
    }

    return [
            { "id" : id + "lower", "color" : CASE_COLOR },
            { "id" : id + "upper", "color" : SQUARE_UPPER_COLOR },
            { "id" : id + "button", "color" : SQUARE_BUTTON_COLOR },
            { "id" : id + "legs", "color" : LEG_COLOR }
        ];
}

// Builds a leg that leaves the side of the case and bends down. "side" is -1 or 1.
function buildSideLeg(context is Context, id is Id, side is number, y is number, dims is map)
{
    const inner = dims.legX / 2 - LEG_THICKNESS / 2;
    const outer = dims.legX / 2 + LEG_THICKNESS / 2;
    const halfWidth = dims.legWidth / 2;
    buildBlock(context, id + "tab",
        [side * (dims.size / 2 - 0.3), y - halfWidth, 1], [side * outer, y + halfWidth, 1 + LEG_THICKNESS]);
    buildBlock(context, id + "down",
        [side * inner, y - halfWidth, -LEG_LENGTH], [side * outer, y + halfWidth, 1 + LEG_THICKNESS]);
}

// Builds a leg that goes straight down from inside the case.
function buildStraightLeg(context is Context, id is Id, x is number, y is number, width is number)
{
    buildBlock(context, id,
        [x - LEG_THICKNESS / 2, y - width / 2, -LEG_LENGTH], [x + LEG_THICKNESS / 2, y + width / 2, 0.5]);
}

// Builds a square block centered on the Z axis, with rounded upright edges. Sizes are in millimeters.
function buildUprightBlock(context is Context, id is Id, half is number, startZ is number, endZ is number, radius is number)
{
    buildBlock(context, id + "block", [-half, -half, startZ], [half, half, endZ]);
    opFillet(context, id + "round", {
                "entities" : qParallelEdges(qCreatedBy(id + "block", EntityType.EDGE), Z_DIRECTION),
                "radius" : radius * millimeter
            });
}

function buildUprightCylinder(context is Context, id is Id, x is number, y is number, radius is number,
    startZ is number, endZ is number)
{
    fCylinder(context, id, {
                "bottomCenter" : vector(x, y, startZ) * millimeter,
                "topCenter" : vector(x, y, endZ) * millimeter,
                "radius" : radius * millimeter
            });
}

// Builds a box between two corners given in millimeters.
function buildBlock(context is Context, id is Id, corner1 is array, corner2 is array)
{
    fCuboid(context, id, {
                "corner1" : vector(corner1) * millimeter,
                "corner2" : vector(corner2) * millimeter
            });
}

// Builds the shapes that will be subtracted for one button: a hole for the button, and optionally room for its case.
function buildPushButtonHoleTool(context is Context, id is Id, button is map, placement is Transform, definition is map)
{
    const clearance = definition.holeClearance / millimeter;
    const caseTop = button.square ? SQUARE_CASE_TOP : TACTILE_PLATE_TOP;
    // A pressed button still needs a hole that reaches its raised height.
    const top = (button.square ? SQUARE_HEIGHT : button.height) + definition.holeExtra / millimeter;

    if (button.square)
    {
        const half = SQUARE_BASE / 2 + clearance;
        buildBlock(context, id + "hole", [-half, -half, caseTop], [half, half, top]);
    }
    else
    {
        buildUprightCylinder(context, id + "hole", 0, 0, button.dims.button / 2 + clearance, caseTop, top);
    }

    if (definition.clearCase)
    {
        // Side legs are slightly wider than the case.
        const halfY = (button.square ? SQUARE_SIZE : button.dims.size) / 2 + clearance;
        const halfX = button.square || button.twoLegs ? halfY : (button.dims.legX + LEG_THICKNESS) / 2 + clearance;
        const rivetTop = button.square ? caseTop : caseTop + RIVET_HEIGHT;
        buildBlock(context, id + "case", [-halfX, -halfY, 0], [halfX, halfY, rivetTop + clearance]);
    }

    opTransform(context, id + "place", {
                "bodies" : qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.SOLID),
                "transform" : placement
            });
}

// Subtracts all the hole shapes, and warns if they missed the selected parts.
function cutPushButtonHoles(context is Context, id is Id, tools is Query, targets is Query)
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

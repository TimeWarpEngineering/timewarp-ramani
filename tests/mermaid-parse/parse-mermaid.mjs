// #region Purpose
// Test-only (063-001, 063-004): parse every .mmd file in a directory with Mermaid and check what it built.
// Usage: node parse-mermaid.mjs <directory>. Prints "ok <file>" or "fail <file>: <message>" per file,
// then "parsed <ok>/<total>", and exits 1 when any file fails. Three diagram types are accepted: Ramani's
// state diagrams (stateDiagram), Taratibu routine flowcharts (flowchart-v2), and sequence diagrams
// (sequence). A sequence diagram is accepted when mermaid.parse accepts it. Anything else fails.
// #endregion
//
// #region Design
// Parsing alone is not enough: Mermaid's state grammar treats `;` as a statement separator, so an
// unescaped `;` in a label still parses but splits the line into made-up states. So after
// mermaid.parse (the stateDiagram grammar and its StateDB, the same code the renderer runs first) the
// check compares the StateDB with the text: the vertices must be exactly the ids the text declares
// (`state "Label" as Id`, `state Id <<choice>>`), each in the composite whose `{ ... }` declares it (a
// top-level edge must not move a nested state), and there must be one edge per `-->` line.
//
// Flowcharts get the same kind of check against the FlowDB: the vertices must be exactly the ids the
// text declares (`Id["…"]`, `Id{"…"}`, `Id(["…"])`), there must be one edge per `-->` line with the
// written endpoints in the written order, and each vertex's shape must match the kind in its label
// (Compute square, Oracle diamond, Gate stadium), so a label that broke out of its quotes is caught.
// Mermaid needs a DOM for DOMPurify, so jsdom supplies one; nothing is rendered.
// #endregion
import { readdir, readFile } from 'node:fs/promises';
import { join } from 'node:path';
import { JSDOM } from 'jsdom';

const { window } = new JSDOM('');
globalThis.window = window;
globalThis.document = window.document;
const { default: mermaid } = await import('mermaid');

const directory = process.argv[2];
if (!directory) {
  console.error('usage: node parse-mermaid.mjs <directory>');
  process.exit(2);
}

function declared(text) {
  const parents = new Map();
  const scopes = [];
  let edges = 0;
  for (const line of text.split('\n')) {
    const alias = /^\s*state "[^"]*" as (\S+?)( \{)?$/.exec(line);
    const choice = /^\s*state (\S+) <<choice>>$/.exec(line);
    const id = alias?.[1] ?? choice?.[1];
    if (id) parents.set(id, scopes.at(-1));
    if (alias?.[2]) scopes.push(id);
    if (/^\s*\}$/.test(line)) scopes.pop();
    if (/^\s*\S+ --> \S+/.test(line) && !/^\s*\[\*\] -->/.test(line)) edges++;
  }
  return { parents, edges };
}

// Region dividers, notes and the `[*]` vertices are Mermaid's own; a state inside a region is parented
// to the region's divider, so its parent is the first ancestor that is not a divider.
function built(data) {
  const byId = new Map(data.nodes.map((node) => [node.id, node]));
  const own = (node) => ['stateStart', 'stateEnd', 'divider', 'note', 'noteGroup'].includes(node.shape);
  const parentOf = (node) => {
    let parent = node.parentId === undefined ? undefined : byId.get(node.parentId);
    while (parent && parent.shape === 'divider') {
      parent = parent.parentId === undefined ? undefined : byId.get(parent.parentId);
    }
    return parent?.id;
  };
  const parents = new Map(data.nodes.filter((node) => !own(node)).map((node) => [node.id, parentOf(node)]));
  const skipped = new Set(data.nodes.filter(own).map((node) => node.id));
  const edges = data.edges.filter((edge) => !skipped.has(edge.start) && !skipped.has(edge.end)).length;
  return { parents, edges };
}

const difference = (ids, map) => [...ids].filter((id) => !map.has(id));

function checkState(text, diagram) {
  const expected = declared(text);
  const actual = built(diagram.db.getData());
  const extra = difference(actual.parents.keys(), expected.parents);
  const missing = difference(expected.parents.keys(), actual.parents);
  if (extra.length > 0 || missing.length > 0) {
    throw new Error(`vertices differ from the declared ids: extra [${extra.join(', ')}], missing [${missing.join(', ')}]`);
  }

  const moved = [...expected.parents].filter(([id, parent]) => actual.parents.get(id) !== parent);
  if (moved.length > 0) {
    throw new Error(`vertices in another scope than declared: ${moved.map(([id, parent]) => `${id} in ${actual.parents.get(id) ?? 'root'}, not ${parent ?? 'root'}`).join('; ')}`);
  }

  if (actual.edges !== expected.edges) {
    throw new Error(`${actual.edges} edges built, ${expected.edges} written`);
  }

  return `${actual.parents.size} vertices, ${actual.edges} edges`;
}

const flowShapes = { Compute: 'square', Oracle: 'diamond', Gate: 'stadium' };

function declaredFlowchart(text) {
  const vertices = new Set();
  const edges = [];
  let arrowLines = 0;
  for (const line of text.split('\n')) {
    const vertex = /^\s*(\w+)(?:\["|\{"|\(\[")/.exec(line);
    if (vertex) vertices.add(vertex[1]);
    if (line.includes('-->')) arrowLines++;
    const edge = /^\s*(\w+) -->(?:\|"[^"]*"\|)? (\w+)$/.exec(line);
    if (edge) edges.push(`${edge[1]}->${edge[2]}`);
  }

  if (edges.length !== arrowLines) {
    throw new Error(`${arrowLines} lines hold -->, ${edges.length} of them are plain \`a --> b\` or \`a -->|"x"| b\` edges`);
  }

  return { vertices, edges };
}

function checkFlowchart(text, diagram) {
  const expected = declaredFlowchart(text);
  const vertices = diagram.db.getVertices();
  const extra = [...vertices.keys()].filter((id) => !expected.vertices.has(id));
  const missing = [...expected.vertices].filter((id) => !vertices.has(id));
  if (extra.length > 0 || missing.length > 0) {
    throw new Error(`vertices differ from the declared ids: extra [${extra.join(', ')}], missing [${missing.join(', ')}]`);
  }

  for (const vertex of vertices.values()) {
    const kind = /^(Compute|Oracle|Gate): /.exec(vertex.text ?? '')?.[1];
    if (kind && vertex.type !== flowShapes[kind]) {
      throw new Error(`vertex ${vertex.id} is a ${kind} drawn as ${vertex.type}, not ${flowShapes[kind]}`);
    }
  }

  const edges = diagram.db.getEdges().map((edge) => `${edge.start}->${edge.end}`);
  if (edges.length !== expected.edges.length) {
    throw new Error(`${edges.length} edges built, ${expected.edges.length} written`);
  }

  const differ = edges.findIndex((edge, index) => edge !== expected.edges[index]);
  if (differ >= 0) {
    throw new Error(`edge ${differ + 1} built as ${edges[differ]}, written as ${expected.edges[differ]}`);
  }

  return `${vertices.size} vertices, ${edges.length} edges`;
}

let failed = 0;
const files = (await readdir(directory)).filter((name) => name.endsWith('.mmd')).sort();
for (const name of files) {
  const text = await readFile(join(directory, name), 'utf8');
  try {
    const result = await mermaid.parse(text);
    const diagram = await mermaid.mermaidAPI.getDiagramFromText(text);
    let summary;
    if (result.diagramType === 'stateDiagram') {
      summary = checkState(text, diagram);
    } else if (result.diagramType === 'flowchart-v2') {
      summary = checkFlowchart(text, diagram);
    } else if (result.diagramType === 'sequence') {
      summary = 'sequenceDiagram';
    } else {
      throw new Error(`diagram type is ${result.diagramType}, not stateDiagram, flowchart-v2, or sequence`);
    }

    console.log(`ok ${name} (${result.diagramType}, ${summary})`);
  } catch (error) {
    failed++;
    console.log(`fail ${name}: ${String(error?.message ?? error).split('\n').join(' | ')}`);
  }
}

console.log(`parsed ${files.length - failed}/${files.length}`);
process.exit(failed === 0 ? 0 : 1);

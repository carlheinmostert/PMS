window.pmsOrganogram = {
    _chart: null,
    _dotNetRef: null,
    _originalData: null,
    _selectedNodeId: null,

    init: function (containerId, data, options, dotNetRef) {
        this._dotNetRef = dotNetRef;
        this._selectedNodeId = null;
        var container = document.getElementById(containerId);
        if (!container || !data || data.length === 0) return;
        this._container = container;

        // Safari workaround: Blazor's IJSRuntime passes data as a special proxy object
        // that d3-org-chart doesn't handle well in Safari. Deep-clone to plain JS objects.
        data = JSON.parse(JSON.stringify(data));

        // Ensure all id/parentId fields are strings — d3-org-chart requires string IDs
        data.forEach(function (n) {
            if (n.id != null) n.id = String(n.id);
            if (n.parentId != null) n.parentId = String(n.parentId);
        });

        // Build a unified tree: departments -> dept heads -> employees
        // 1. Department heads: re-parent them under their department node
        var deptIds = {};
        data.forEach(function (n) { if (n.nodeType === 'department') deptIds[n.id] = true; });

        data.forEach(function (n) {
            if (n.nodeType === 'employee' && n.isDepartmentHead && n.departmentId) {
                var deptId = String(n.departmentId);
                if (deptIds[deptId]) {
                    n.parentId = deptId; // head becomes child of their department
                }
            }
        });

        // 2. Employees whose manager is in a different department: re-parent under their own dept head
        var headByDept = {};
        data.forEach(function (n) {
            if (n.nodeType === 'employee' && n.isDepartmentHead && n.departmentId) {
                headByDept[String(n.departmentId)] = n.id;
            }
        });

        var employeeMap = {};
        data.forEach(function (n) { if (n.nodeType === 'employee') employeeMap[n.id] = n; });

        data.forEach(function (n) {
            if (n.nodeType === 'employee' && !n.isDepartmentHead && n.parentId && n.departmentId) {
                var manager = employeeMap[String(n.parentId)];
                // If manager is in a different department (or not found), re-parent under own dept head
                if (manager && String(manager.departmentId) !== String(n.departmentId)) {
                    var myHead = headByDept[String(n.departmentId)];
                    if (myHead && myHead !== n.id) {
                        n.parentId = myHead;
                    }
                }
            }
        });

        // 3. Employees with no manager and not a dept head: attach to their dept head
        data.forEach(function (n) {
            if (n.nodeType === 'employee' && !n.isDepartmentHead && !n.parentId && n.departmentId) {
                var myHead = headByDept[String(n.departmentId)];
                if (myHead && myHead !== n.id) {
                    n.parentId = myHead;
                }
            }
        });

        // 4. Ensure single root — inject virtual company node if needed
        var roots = data.filter(function (n) { return !n.parentId; });
        if (roots.length > 1) {
            var virtualRoot = {
                id: '00000000-0000-0000-0000-000000000000',
                parentId: null,
                name: 'Organisation',
                title: '',
                nodeType: 'department',
                employeeCount: data.length,
                childDepartmentCount: roots.length,
                directReportsCount: roots.length,
                isDepartmentHead: false
            };
            data = [virtualRoot].concat(data);
            roots.forEach(function (r) {
                r.parentId = virtualRoot.id;
            });
        }

        // Store a deep copy of the fully unified data for focus/drill-down
        this._originalData = JSON.parse(JSON.stringify(data));

        try {
            console.log('[Organogram] Container size:', container.clientWidth, 'x', container.clientHeight);
            console.log('[Organogram] Data nodes:', data.length);
            console.log('[Organogram] Roots:', data.filter(function(n) { return !n.parentId; }).length);

            this._chart = new d3.OrgChart()
                .container('#' + containerId)
                .data(data)
                .setActiveNodeCentered(false)
                .nodeButtonWidth(function (d) { return 0; })
                .nodeButtonHeight(function (d) { return 0; })
                .buttonContent(function () { return ''; })
                .nodeButtonX(function () { return -9999; })
                .nodeButtonY(function () { return -9999; })
                .initialExpandLevel(1)
                .nodeWidth(function (d) { return d.data.nodeType === 'department' ? 240 : 200; })
                .nodeHeight(function (d) { return d.data.nodeType === 'department' ? 100 : 80; })
                .compactMarginBetween(function (d) { return 25; })
                .compactMarginPair(function (d) { return 50; })
                .neighbourMargin(function (a, b) { return 25; })
                .siblingsMargin(function (d) { return 25; })
                .childrenMargin(function (d) { return 60; })
                .linkUpdate(function (d, i, arr) {
                    d3.select(this)
                        .attr('stroke', '#4b5563')
                        .attr('stroke-width', 2);
                })
                .nodeContent(function (d) {
                    var n = d.data;
                    var initials = n.name ? n.name.split(' ').map(function(w){return w[0]}).join('').substring(0,2) : '?';
                    var headBadge = n.isDepartmentHead ? ' *' : '';
                    var reports = n.directReportsCount > 0 ? '<div style="color:#3b82f6;font-size:11px;margin-top:2px">' + n.directReportsCount + ' reports</div>' : '';

                    // SVG icons for card content (not action buttons — those are added as SVG elements outside foreignObject)
                    var deptIcon = '<svg width="14" height="14" viewBox="0 0 24 24" fill="#8b949e" style="flex-shrink:0;margin-right:6px;vertical-align:middle">'
                        + '<path d="M22 11V3h-7v3H9V3H2v8h7V8h2v10h4v3h7v-8h-7v3h-2V8h2v3h7zM7 9H4V5h3v4zm10 6h3v4h-3v-4zm0-10h3v4h-3V5z"/></svg>';
                    var crownIcon = '<svg width="14" height="14" viewBox="0 0 24 24" fill="#f59e0b" style="flex-shrink:0">'
                        + '<path d="M5 16L3 5l5.5 5L12 4l3.5 6L21 5l-2 11H5zm0 2v2h14v-2H5z"/></svg>';
                    var peopleIcon = '<svg width="12" height="12" viewBox="0 0 24 24" fill="#fff" style="flex-shrink:0">'
                        + '<path d="M16 11c1.66 0 2.99-1.34 2.99-3S17.66 5 16 5c-1.66 0-3 1.34-3 3s1.34 3 3 3zm-8 0c1.66 0 2.99-1.34 2.99-3S9.66 5 8 5C6.34 5 5 6.34 5 8s1.34 3 3 3zm0 2c-2.33 0-7 1.17-7 3.5V19h14v-2.5c0-2.33-4.67-3.5-7-3.5zm8 0c-.29 0-.62.02-.97.05 1.16.84 1.97 1.97 1.97 3.45V19h6v-2.5c0-2.33-4.67-3.5-7-3.5z"/></svg>';

                    if (n.nodeType === 'department') {
                        return '<div data-node-id="' + n.id + '" class="org-node" style="background:#000;border:2px solid #7a7a7a;border-radius:10px;padding:12px 16px;width:100%;height:100%;color:white;font-family:system-ui;overflow:hidden;cursor:pointer">'
                            + '<div data-testid="org-node-name" style="font-size:14px;font-weight:700;color:#f0f3f6;display:flex;align-items:center">' + deptIcon + n.name + '</div>'
                            + '<div style="font-size:12px;color:#fff;margin-top:4px">Head: ' + (n.title || 'Unassigned') + '</div>'
                            + '<div style="display:flex;gap:16px;margin-top:8px">'
                            + '<div style="color:#3b82f6;font-size:11px"><span style="font-weight:700;font-size:14px">' + (n.employeeCount || 0) + '</span> people</div>'
                            + '<div style="color:#6b7280;font-size:11px"><span style="font-weight:700;font-size:14px">' + (n.childDepartmentCount || 0) + '</span> sub-depts</div>'
                            + '</div></div>';
                    }

                    var headerIcon = n.isDepartmentHead ? crownIcon : peopleIcon;

                    return '<div data-node-id="' + n.id + '" class="org-node" style="background:#1c2333;border:2px solid #3b82f6;border-radius:8px;width:100%;height:100%;font-family:system-ui;overflow:hidden;cursor:pointer">'
                        + '<div style="background:#3b82f6;padding:6px 12px;display:flex;align-items:center;gap:8px">'
                        + '<div style="width:28px;height:28px;border-radius:50%;background:#6b7280;display:flex;align-items:center;justify-content:center;color:#fff;font-size:11px;font-weight:700;flex-shrink:0">' + initials + '</div>'
                        + '<div data-testid="org-node-name" style="color:#fff;font-size:12px;font-weight:600;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;display:flex;align-items:center;gap:6px">'
                        + n.name + headBadge
                        + '<span style="display:inline-flex;align-items:center">' + headerIcon + '</span>'
                        + '</div>'
                        + '</div>'
                        + '<div style="padding:6px 12px">'
                        + '<div style="color:#fff;font-size:11px">' + (n.title || '') + '</div>'
                        + reports
                        + '</div></div>';
                })
                .onNodeClick(function (d) {
                    var clickedId = String(d.data.id);
                    var wasSelected = window.pmsOrganogram._selectedNodeId === clickedId;

                    if (wasSelected) {
                        window.pmsOrganogram.clearSelection();
                    } else {
                        window.pmsOrganogram.selectNode(clickedId);
                    }

                    if (window.pmsOrganogram._dotNetRef) {
                        window.pmsOrganogram._dotNetRef.invokeMethodAsync(
                            'OnNodeClickedJs',
                            d.data.id,
                            d.data.nodeType
                        );
                    }
                })
                .render();

            // Safari: wrap render() to force duration(0) on re-renders
            // The initial render works, but subsequent renders break foreignObject positioning
            // because d3 transitions animate the g elements and Safari doesn't follow
            var isSafari = /^((?!chrome|android).)*safari/i.test(navigator.userAgent);
            if (isSafari) {
                console.log('[Organogram] Safari detected - wrapping render to force duration(0)');
                var chartRef = this._chart;
                var origDuration = chartRef.duration();
                var origRender = chartRef.render.bind(chartRef);
                chartRef.render = function () {
                    chartRef.duration(0);
                    var result = origRender();
                    chartRef.duration(origDuration);
                    return result;
                };
            }

            // Watch for container resize (e.g., when detail panel opens/closes)
            // DO NOT call render() on resize — it breaks Safari's foreignObject positioning
            var self = this;
            this._resizeObserver = new ResizeObserver(function () {
                // Update SVG dimensions to match container without calling render()
                // render() breaks Safari foreignObject positioning
                if (self._chart && self._container) {
                    var state = self._chart.getChartState();
                    if (state && state.svg) {
                        var w = self._container.clientWidth;
                        var h = self._container.clientHeight;
                        state.svg.attr('width', w).attr('height', h);
                    }
                }
            });
            this._resizeObserver.observe(container);

            // Add floating SVG action icons and intercept expand buttons (Safari-safe)
            // Delay to ensure d3 has finished creating g.node elements
            var self2 = this;
            setTimeout(function () {
                self2._addNodeActionIcons();
            }, 500);

            console.log('[Organogram] Chart rendered and fit successfully');
        } catch (e) {
            console.error('[Organogram] Init error:', e);
        }

        if (options && options.enableDragDrop) {
            this._chart.dragEnabled(true)
                .onNodeDrop(function (sourceId, targetId) {
                    if (window.pmsOrganogram._dotNetRef) {
                        window.pmsOrganogram._dotNetRef.invokeMethodAsync('OnNodeDroppedJs', sourceId, targetId);
                    }
                });
        }
    },

    _addNodeActionIcons: function () {
        if (!this._chart) return;
        var state = this._chart.getChartState();
        if (!state || !state.svg) return;
        var svgNode = state.svg.node();

        // Remove any previously added action icons and hit areas
        var old = svgNode.querySelectorAll('.org-action-icon-container, .org-hover-hitarea');
        old.forEach(function (el) { el.remove(); });

        var nodeGs = svgNode.querySelectorAll('g.node');
        console.log('[Organogram] _addNodeActionIcons: found', nodeGs.length, 'g.node elements');
        var svgNS = 'http://www.w3.org/2000/svg';

        nodeGs.forEach(function (g) {
            if (!g.__data__ || !g.__data__.data) return;
            var nodeData = g.__data__.data;
            var nodeId = String(nodeData.id);
            var nodeW = g.__data__.width || (nodeData.nodeType === 'department' ? 240 : 200);

            // --- Invisible hit area rect above the card ---
            // Extends the g element's bounding box so mouseenter/mouseleave
            // covers both the card and the icon zone above it.
            var hitArea = document.createElementNS(svgNS, 'rect');
            hitArea.setAttribute('class', 'org-hover-hitarea');
            hitArea.setAttribute('x', String(nodeW - 80));
            hitArea.setAttribute('y', '-32');
            hitArea.setAttribute('width', '80');
            hitArea.setAttribute('height', '42');
            hitArea.setAttribute('fill', 'transparent');
            hitArea.setAttribute('pointer-events', 'all');
            g.appendChild(hitArea);

            // --- Icon container group (hidden by default) ---
            var iconContainer = document.createElementNS(svgNS, 'g');
            iconContainer.setAttribute('class', 'org-action-icon-container');
            iconContainer.style.display = 'none';

            // --- Drill-down icon (magnifier+) ---
            var drillGroup = document.createElementNS(svgNS, 'g');
            drillGroup.setAttribute('transform', 'translate(' + (nodeW - 76) + ', -27)');
            drillGroup.style.cursor = 'pointer';

            var drillBg = document.createElementNS(svgNS, 'rect');
            drillBg.setAttribute('width', '22');
            drillBg.setAttribute('height', '22');
            drillBg.setAttribute('rx', '4');
            drillBg.setAttribute('fill', 'rgba(0,0,0,0.08)');
            drillBg.setAttribute('stroke', 'rgba(0,0,0,0.2)');
            drillBg.setAttribute('stroke-width', '1');
            drillGroup.appendChild(drillBg);

            var drillIcon = document.createElementNS(svgNS, 'g');
            drillIcon.setAttribute('transform', 'translate(3, 3)');
            var drillCircle = document.createElementNS(svgNS, 'circle');
            drillCircle.setAttribute('cx', '7');
            drillCircle.setAttribute('cy', '7');
            drillCircle.setAttribute('r', '5');
            drillCircle.setAttribute('fill', 'none');
            drillCircle.setAttribute('stroke', '#374151');
            drillCircle.setAttribute('stroke-width', '1.8');
            drillIcon.appendChild(drillCircle);
            var drillHandle = document.createElementNS(svgNS, 'line');
            drillHandle.setAttribute('x1', '11');
            drillHandle.setAttribute('y1', '11');
            drillHandle.setAttribute('x2', '15');
            drillHandle.setAttribute('y2', '15');
            drillHandle.setAttribute('stroke', '#374151');
            drillHandle.setAttribute('stroke-width', '1.8');
            drillHandle.setAttribute('stroke-linecap', 'round');
            drillIcon.appendChild(drillHandle);
            var drillPlus1 = document.createElementNS(svgNS, 'line');
            drillPlus1.setAttribute('x1', '7');
            drillPlus1.setAttribute('y1', '4');
            drillPlus1.setAttribute('x2', '7');
            drillPlus1.setAttribute('y2', '10');
            drillPlus1.setAttribute('stroke', '#374151');
            drillPlus1.setAttribute('stroke-width', '1.5');
            drillPlus1.setAttribute('stroke-linecap', 'round');
            drillIcon.appendChild(drillPlus1);
            var drillPlus2 = document.createElementNS(svgNS, 'line');
            drillPlus2.setAttribute('x1', '4');
            drillPlus2.setAttribute('y1', '7');
            drillPlus2.setAttribute('x2', '10');
            drillPlus2.setAttribute('y2', '7');
            drillPlus2.setAttribute('stroke', '#374151');
            drillPlus2.setAttribute('stroke-width', '1.5');
            drillPlus2.setAttribute('stroke-linecap', 'round');
            drillIcon.appendChild(drillPlus2);
            drillGroup.appendChild(drillIcon);

            var drillTitle = document.createElementNS(svgNS, 'title');
            drillTitle.textContent = 'Drill down';
            drillGroup.appendChild(drillTitle);

            var drillElements = [drillCircle, drillHandle, drillPlus1, drillPlus2];
            drillGroup.addEventListener('mouseenter', function () {
                drillBg.setAttribute('fill', 'rgba(59,130,246,0.5)');
                drillElements.forEach(function (el) { el.setAttribute('stroke', '#fff'); });
            });
            drillGroup.addEventListener('mouseleave', function () {
                drillBg.setAttribute('fill', 'rgba(0,0,0,0.08)');
                drillElements.forEach(function (el) { el.setAttribute('stroke', '#374151'); });
            });
            drillGroup.addEventListener('click', function (e) {
                e.stopPropagation();
                window.pmsOrganogram.focusNode(nodeId);
            });

            iconContainer.appendChild(drillGroup);

            // --- Expand icon (tree hierarchy) ---
            var expandGroup = document.createElementNS(svgNS, 'g');
            expandGroup.setAttribute('transform', 'translate(' + (nodeW - 49) + ', -27)');
            expandGroup.style.cursor = 'pointer';

            var expandBg = document.createElementNS(svgNS, 'rect');
            expandBg.setAttribute('width', '22');
            expandBg.setAttribute('height', '22');
            expandBg.setAttribute('rx', '4');
            expandBg.setAttribute('fill', 'rgba(0,0,0,0.08)');
            expandBg.setAttribute('stroke', 'rgba(0,0,0,0.2)');
            expandBg.setAttribute('stroke-width', '1');
            expandGroup.appendChild(expandBg);

            var expandIcon = document.createElementNS(svgNS, 'g');
            expandIcon.setAttribute('transform', 'translate(3, 3)');
            var topRect = document.createElementNS(svgNS, 'rect');
            topRect.setAttribute('x', '5.5');
            topRect.setAttribute('y', '1');
            topRect.setAttribute('width', '5');
            topRect.setAttribute('height', '4');
            topRect.setAttribute('rx', '1');
            topRect.setAttribute('fill', '#374151');
            expandIcon.appendChild(topRect);
            var vLine = document.createElementNS(svgNS, 'line');
            vLine.setAttribute('x1', '8');
            vLine.setAttribute('y1', '5');
            vLine.setAttribute('x2', '8');
            vLine.setAttribute('y2', '9');
            vLine.setAttribute('stroke', '#374151');
            vLine.setAttribute('stroke-width', '1.5');
            expandIcon.appendChild(vLine);
            var hLine = document.createElementNS(svgNS, 'line');
            hLine.setAttribute('x1', '3');
            hLine.setAttribute('y1', '9');
            hLine.setAttribute('x2', '13');
            hLine.setAttribute('y2', '9');
            hLine.setAttribute('stroke', '#374151');
            hLine.setAttribute('stroke-width', '1.5');
            expandIcon.appendChild(hLine);
            var lLine = document.createElementNS(svgNS, 'line');
            lLine.setAttribute('x1', '3');
            lLine.setAttribute('y1', '9');
            lLine.setAttribute('x2', '3');
            lLine.setAttribute('y2', '11');
            lLine.setAttribute('stroke', '#374151');
            lLine.setAttribute('stroke-width', '1.5');
            expandIcon.appendChild(lLine);
            var leftRect = document.createElementNS(svgNS, 'rect');
            leftRect.setAttribute('x', '0.5');
            leftRect.setAttribute('y', '11');
            leftRect.setAttribute('width', '5');
            leftRect.setAttribute('height', '4');
            leftRect.setAttribute('rx', '1');
            leftRect.setAttribute('fill', '#374151');
            expandIcon.appendChild(leftRect);
            var rLine = document.createElementNS(svgNS, 'line');
            rLine.setAttribute('x1', '13');
            rLine.setAttribute('y1', '9');
            rLine.setAttribute('x2', '13');
            rLine.setAttribute('y2', '11');
            rLine.setAttribute('stroke', '#374151');
            rLine.setAttribute('stroke-width', '1.5');
            expandIcon.appendChild(rLine);
            var rightRect = document.createElementNS(svgNS, 'rect');
            rightRect.setAttribute('x', '10.5');
            rightRect.setAttribute('y', '11');
            rightRect.setAttribute('width', '5');
            rightRect.setAttribute('height', '4');
            rightRect.setAttribute('rx', '1');
            rightRect.setAttribute('fill', '#374151');
            expandIcon.appendChild(rightRect);
            expandGroup.appendChild(expandIcon);

            var expandTitle = document.createElementNS(svgNS, 'title');
            expandTitle.textContent = 'Expand Full Hierarchy';
            expandGroup.appendChild(expandTitle);

            var expandFills = [topRect, leftRect, rightRect];
            var expandStrokes = [vLine, hLine, lLine, rLine];
            expandGroup.addEventListener('mouseenter', function () {
                expandBg.setAttribute('fill', 'rgba(16,185,129,0.5)');
                expandFills.forEach(function (el) { el.setAttribute('fill', '#fff'); });
                expandStrokes.forEach(function (el) { el.setAttribute('stroke', '#fff'); });
            });
            expandGroup.addEventListener('mouseleave', function () {
                expandBg.setAttribute('fill', 'rgba(0,0,0,0.08)');
                expandFills.forEach(function (el) { el.setAttribute('fill', '#374151'); });
                expandStrokes.forEach(function (el) { el.setAttribute('stroke', '#374151'); });
            });
            expandGroup.addEventListener('click', function (e) {
                e.stopPropagation();
                window.pmsOrganogram.expandNode(nodeId);
            });

            iconContainer.appendChild(expandGroup);

            // --- Toggle next level icon (chevron down / up) ---
            var toggleGroup = document.createElementNS(svgNS, 'g');
            toggleGroup.setAttribute('class', 'org-action-icon');
            toggleGroup.setAttribute('transform', 'translate(' + (nodeW - 22) + ', -27)');
            toggleGroup.style.cursor = 'pointer';

            var toggleBg = document.createElementNS(svgNS, 'rect');
            toggleBg.setAttribute('width', '22');
            toggleBg.setAttribute('height', '22');
            toggleBg.setAttribute('rx', '4');
            toggleBg.setAttribute('fill', 'rgba(0,0,0,0.08)');
            toggleBg.setAttribute('stroke', 'rgba(0,0,0,0.2)');
            toggleBg.setAttribute('stroke-width', '1');
            toggleGroup.appendChild(toggleBg);

            // Chevron down icon (V shape)
            var chevron = document.createElementNS(svgNS, 'path');
            chevron.setAttribute('d', 'M6,8 L11,14 L16,8');
            chevron.setAttribute('fill', 'none');
            chevron.setAttribute('stroke', '#374151');
            chevron.setAttribute('stroke-width', '2');
            chevron.setAttribute('stroke-linecap', 'round');
            chevron.setAttribute('stroke-linejoin', 'round');
            toggleGroup.appendChild(chevron);

            var toggleTitle = document.createElementNS(svgNS, 'title');
            toggleTitle.textContent = 'Expand Next Level (or double-click card)';
            toggleGroup.appendChild(toggleTitle);

            toggleGroup.addEventListener('mouseenter', function () {
                toggleBg.setAttribute('fill', 'rgba(99,102,241,0.5)');
                chevron.setAttribute('stroke', '#fff');
            });
            toggleGroup.addEventListener('mouseleave', function () {
                toggleBg.setAttribute('fill', 'rgba(0,0,0,0.08)');
                chevron.setAttribute('stroke', '#374151');
            });
            toggleGroup.addEventListener('click', function (e) {
                e.stopPropagation();
                window.pmsOrganogram.toggleNextLevel(nodeId);
            });

            iconContainer.appendChild(toggleGroup);

            // Append to g: hitArea first (already appended), then iconContainer
            g.appendChild(iconContainer);

            // --- Hover show/hide on the g element itself ---
            // The g's bounding box includes the hit area rect, so hovering
            // above the card (in the icon zone) keeps the container visible.
            g.addEventListener('mouseenter', function () {
                iconContainer.style.display = '';
            });
            g.addEventListener('mouseleave', function () {
                iconContainer.style.display = 'none';
            });
            g.addEventListener('dblclick', function (e) {
                e.stopPropagation();
                window.pmsOrganogram.toggleNextLevel(nodeId);
            });
        });
    },

    selectNode: function (nodeId) {
        var id = nodeId ? String(nodeId) : null;
        this._selectedNodeId = id;
        // Use CSS class on the SVG container to drive selection styling
        // This avoids touching foreignObject DOM which breaks Safari
        this._updateSelectionClass();
    },

    _updateSelectionStyles: function () {
        if (!this._chart) return;
        var sel = this._selectedNodeId;
        var svg = this._chart.getChartState().svg;
        if (!svg) return;
        svg.selectAll('.node-foreign-object-div > div').each(function () {
            var div = this;
            var nodeId = null;
            // Walk up to find the node data
            try {
                var fo = div.closest ? div.closest('foreignObject') : div.parentElement;
                var g = fo ? fo.parentElement : null;
                if (g && g.__data__) nodeId = String(g.__data__.data.id);
            } catch (e) {}

            if (!sel) {
                // No selection — reset all
                div.style.opacity = '';
            } else if (nodeId === sel) {
                // Selected node
                div.style.opacity = '';
                var inner = div.firstElementChild;
                if (inner) {
                    inner.style.border = '3px solid #f59e0b';
                    inner.style.boxShadow = '0 0 12px rgba(245,158,11,0.3)';
                }
            } else {
                // Dimmed node
                div.style.opacity = '0.65';
                var inner = div.firstElementChild;
                if (inner) {
                    // Reset any previous selection border
                    inner.style.boxShadow = 'none';
                }
            }
        });
    },

    clearSelection: function () {
        this._selectedNodeId = null;
        this._updateSelectionClass();
    },


    _updateSelectionClass: function () {
        // Safari cannot handle ANY DOM changes inside foreignObject.
        // Use SVG overlay rects instead — add/remove SVG elements only, never touch foreignObject.
        if (!this._chart) return;
        var state = this._chart.getChartState();
        if (!state || !state.svg) return;
        var svgNode = state.svg.node();

        // Remove previous highlight overlay
        var old = svgNode.querySelectorAll('.org-highlight-overlay');
        old.forEach(function (el) { el.remove(); });

        var sel = this._selectedNodeId;
        if (!sel || !state.allNodes) return;

        // Find the selected node's data to get dimensions
        var node = state.allNodes.filter(function (n) { return String(n.data.id) === sel; })[0];
        if (!node) return;

        // Find the g element for this node and append an SVG rect overlay
        var nodeGs = svgNode.querySelectorAll('g.node');
        nodeGs.forEach(function (g) {
            if (g.__data__ && String(g.__data__.data.id) === sel) {
                var w = node.width || 200;
                var h = node.height || 80;
                var svgNS = 'http://www.w3.org/2000/svg';
                var pad = 6;

                // Background glow BEHIND the card — inserted as first child of g
                // so it renders behind the foreignObject, never intercepts clicks
                var glow = document.createElementNS(svgNS, 'rect');
                glow.setAttribute('class', 'org-highlight-overlay');
                glow.setAttribute('x', String(-pad));
                glow.setAttribute('y', String(-pad));
                glow.setAttribute('width', String(w + pad * 2));
                glow.setAttribute('height', String(h + pad * 2));
                glow.setAttribute('rx', '12');
                glow.setAttribute('fill', 'rgba(245, 158, 11, 0.15)');
                glow.setAttribute('stroke', 'rgba(245, 158, 11, 0.4)');
                glow.setAttribute('stroke-width', '2');
                glow.setAttribute('pointer-events', 'none');
                // Insert as FIRST child so it renders BEHIND the foreignObject and card
                g.insertBefore(glow, g.firstChild);
            }
        });
    },

    fit: function () {
        if (this._chart) {
            this._chart.fit();
        }
    },

    _renderNode: function (d) {
        var data = d.data;
        var isSelected = this._selectedNodeId && String(data.id) === String(this._selectedNodeId);
        var dimStyle = (this._selectedNodeId && !isSelected) ? '' : '';
        var selectedBorder = isSelected ? 'border:3px solid #f59e0b;box-shadow:0 0 12px rgba(245,158,11,0.3);' : '';

        // SVG icons — matching Material icons used in nav: AccountTree for depts, People for employees
        var deptIcon = '<svg width="14" height="14" viewBox="0 0 24 24" fill="#8b949e" style="flex-shrink:0;margin-right:6px;vertical-align:middle">'
            + '<path d="M22 11V3h-7v3H9V3H2v8h7V8h2v10h4v3h7v-8h-7v3h-2V8h2v3h7zM7 9H4V5h3v4zm10 6h3v4h-3v-4zm0-10h3v4h-3V5z"/></svg>';

        var peopleIcon = '<svg width="12" height="12" viewBox="0 0 24 24" fill="#fff" style="flex-shrink:0">'
            + '<path d="M16 11c1.66 0 2.99-1.34 2.99-3S17.66 5 16 5c-1.66 0-3 1.34-3 3s1.34 3 3 3zm-8 0c1.66 0 2.99-1.34 2.99-3S9.66 5 8 5C6.34 5 5 6.34 5 8s1.34 3 3 3zm0 2c-2.33 0-7 1.17-7 3.5V19h14v-2.5c0-2.33-4.67-3.5-7-3.5zm8 0c-.29 0-.62.02-.97.05 1.16.84 1.97 1.97 1.97 3.45V19h6v-2.5c0-2.33-4.67-3.5-7-3.5z"/></svg>';

        var crownIcon = '<svg width="14" height="14" viewBox="0 0 24 24" fill="#f59e0b" style="flex-shrink:0">'
            + '<path d="M5 16L3 5l5.5 5L12 4l3.5 6L21 5l-2 11H5zm0 2v2h14v-2H5z"/></svg>';

        if (data.nodeType === 'department') {
            var borderStyle = isSelected
                ? 'border:3px solid #f59e0b;box-shadow:0 0 12px rgba(245,158,11,0.3);'
                : 'border:2px solid #7a7a7a;';
            return '<div style="position:relative;background:#000000;' + borderStyle + 'border-radius:10px;padding:16px 20px;width:100%;height:100%;font-family:system-ui,sans-serif;cursor:pointer;overflow:hidden;' + dimStyle + '">'
                + '<div data-testid="org-node-name" style="color:#f0f3f6;font-size:14px;font-weight:700;padding-right:20px;display:flex;align-items:center">' + deptIcon + data.name + '</div>'
                + '<div style="color:#ffffff;font-size:12px;margin-top:4px">Head: ' + (data.title || 'Unassigned') + '</div>'
                + '<div style="display:flex;gap:16px;margin-top:10px">'
                + '<div style="color:#3b82f6;font-size:11px"><span style="font-weight:700;font-size:14px">' + (data.employeeCount || 0) + '</span> people</div>'
                + '<div style="color:#6b7280;font-size:11px"><span style="font-weight:700;font-size:14px">' + (data.childDepartmentCount || 0) + '</span> sub-depts</div>'
                + '</div></div>';
        }

        var initials = data.name.split(' ').map(function(n) { return n[0]; }).join('').substring(0, 2);
        var reportsText = data.directReportsCount > 0
            ? '<div style="color:#3b82f6;font-size:11px;margin-top:4px">' + data.directReportsCount + ' direct reports</div>'
            : '';

        var headerIcon = data.isDepartmentHead ? crownIcon : peopleIcon;

        var borderStyle = isSelected
            ? 'border:3px solid #f59e0b;box-shadow:0 0 12px rgba(245,158,11,0.3);'
            : 'border:2px solid #3b82f6;';

        return '<div style="position:relative;background:#1c2333;' + borderStyle + 'border-radius:8px;width:100%;height:100%;font-family:system-ui,sans-serif;cursor:pointer;overflow:hidden;' + dimStyle + '">'
            + '<div style="background:#3b82f6;padding:6px 12px;display:flex;align-items:center;gap:8px">'
            + '<div style="width:28px;height:28px;border-radius:50%;background:#6b7280;display:flex;align-items:center;justify-content:center;color:#fff;font-size:11px;font-weight:700;flex-shrink:0">' + initials + '</div>'
            + '<div data-testid="org-node-name" style="color:#fff;font-size:12px;font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;display:flex;align-items:center;gap:6px">'
            + data.name
            + '<span style="display:inline-flex;align-items:center">' + headerIcon + '</span>'
            + '</div>'
            + '</div>'
            + '<div style="padding:6px 12px">'
            + '<div style="color:#ffffff;font-size:11px">' + (data.title || '') + '</div>'
            + reportsText
            + '</div></div>';
    },

    updateData: function (data) {
        if (this._chart) {
            // Capture current expansion state before replacing data
            var state = this._chart.getChartState();
            var expandedIds = {};
            if (state && state.allNodes) {
                state.allNodes.forEach(function (n) {
                    if (n.children || n.data._expanded) {
                        expandedIds[String(n.data.id)] = true;
                    }
                });
            }
            // Also capture current zoom transform
            var svgNode = state && state.svg ? state.svg.node() : null;
            var savedTransform = svgNode ? d3.zoomTransform(svgNode) : null;

            // Deep clone to avoid mutating the original
            data = JSON.parse(JSON.stringify(data));

            // Ensure string IDs
            data.forEach(function (n) {
                if (n.id != null) n.id = String(n.id);
                if (n.parentId != null) n.parentId = String(n.parentId);
            });

            // Re-run tree unification (same logic as init)
            var deptIds = {};
            data.forEach(function (n) { if (n.nodeType === 'department') deptIds[n.id] = true; });
            data.forEach(function (n) {
                if (n.nodeType === 'employee' && n.isDepartmentHead && n.departmentId) {
                    var deptId = String(n.departmentId);
                    if (deptIds[deptId]) n.parentId = deptId;
                }
            });
            var headByDept = {};
            data.forEach(function (n) {
                if (n.nodeType === 'employee' && n.isDepartmentHead && n.departmentId)
                    headByDept[String(n.departmentId)] = n.id;
            });
            var empMap = {};
            data.forEach(function (n) { if (n.nodeType === 'employee') empMap[n.id] = n; });
            data.forEach(function (n) {
                if (n.nodeType === 'employee' && !n.isDepartmentHead && n.parentId && n.departmentId) {
                    var mgr = empMap[String(n.parentId)];
                    if (mgr && String(mgr.departmentId) !== String(n.departmentId)) {
                        var myHead = headByDept[String(n.departmentId)];
                        if (myHead && myHead !== n.id) n.parentId = myHead;
                    }
                }
            });
            data.forEach(function (n) {
                if (n.nodeType === 'employee' && !n.isDepartmentHead && !n.parentId && n.departmentId) {
                    var myHead = headByDept[String(n.departmentId)];
                    if (myHead && myHead !== n.id) n.parentId = myHead;
                }
            });
            var roots = data.filter(function (n) { return !n.parentId; });
            if (roots.length > 1) {
                var vr = { id: '00000000-0000-0000-0000-000000000000', parentId: null, name: 'Organisation', nodeType: 'department', employeeCount: data.length, childDepartmentCount: roots.length };
                data = [vr].concat(data);
                roots.forEach(function (r) { r.parentId = vr.id; });
            }

            // Update original data reference for focus/drill-down
            this._originalData = JSON.parse(JSON.stringify(data));

            // Set _expanded flags on the raw data BEFORE passing to d3-org-chart
            // d3-org-chart reads _expanded from the data objects during stratify
            data.forEach(function (n) {
                if (expandedIds[String(n.id)]) {
                    n._expanded = true;
                }
            });

            // Update chart data and render
            this._chart.data(data).render();

            // Restore zoom/pan position
            if (savedTransform && state.svg && state.zoomBehavior) {
                state.svg.call(state.zoomBehavior.transform, savedTransform);
            }

            this._addNodeActionIcons();
        }
    },

    setCentered: function (nodeId) {
        console.log('[Organogram] setCentered called with:', nodeId);
        if (this._chart) {
            var id = String(nodeId);
            var state = this._chart.getChartState();
            if (state && state.allNodes) {
                // Find the node
                var node = state.allNodes.filter(function(n) { return String(n.data.id) === id; })[0];
                if (node) {
                    // Get the current zoom transform
                    var svgNode = state.svg.node();
                    // Use chart-wrapper div (the visible chart area) for dimensions
                    // This correctly accounts for the detail panel taking space
                    var chartWrapper = document.getElementById('chart-wrapper') || this._container || svgNode.parentElement;
                    var containerWidth = chartWrapper.clientWidth;
                    var containerHeight = chartWrapper.clientHeight;
                    // node x,y are in the tree layout coordinate space
                    // The chart has a centerG group with its own transform that offsets the tree
                    var targetX = node.x;
                    var targetY = node.y;

                    // Account for the layout's nodeUpdateTransform offset
                    var layout = state.layoutBindings[state.layout];
                    var nodeW = node.width || state.nodeWidth(node) || 200;
                    var nodeH = node.height || state.nodeHeight(node) || 80;

                    // For 'top' layout: nodeUpdateTransform is translate(x - width/2, y)
                    // The node visual center is at (x, y + height/2) in chart coordinates

                    // Also account for centerG transform
                    var centerGTransform = '';
                    if (state.centerG) {
                        centerGTransform = state.centerG.attr('transform') || '';
                    }
                    var centerOffsetX = 0, centerOffsetY = 0;
                    var centerMatch = centerGTransform.match(/translate\(([-\d.]+)[,\s]+([-\d.]+)\)/);
                    if (centerMatch) {
                        centerOffsetX = parseFloat(centerMatch[1]);
                        centerOffsetY = parseFloat(centerMatch[2]);
                    }

                    // Absolute position in SVG space
                    var absX = targetX + centerOffsetX;
                    var absY = targetY + nodeH / 2 + centerOffsetY;

                    console.log('[Organogram] centering - wrapper:', containerWidth, 'x', containerHeight,
                        'node:', targetX, targetY, 'centerG offset:', centerOffsetX, centerOffsetY, 'abs:', absX, absY);

                    // Use d3 zoom to pan (preserves current scale)
                    var currentTransform = d3.zoomTransform(svgNode);
                    var scale = currentTransform.k;
                    var newX = containerWidth / 2 - absX * scale;
                    var newY = containerHeight * 0.10 - absY * scale;
                    var newTransform = d3.zoomIdentity.translate(newX, newY).scale(scale);

                    state.svg.transition().duration(300).call(state.zoomBehavior.transform, newTransform);
                    return;
                }
            }
        }
    },

    expandNode: function (nodeId) {
        if (this._chart) {
            var id = String(nodeId);
            var chart = this._chart;
            var state = chart.getChartState();

            // Build a parent->children map from the data
            var childrenMap = {};
            state.allNodes.forEach(function(n) {
                var pid = n.data.parentId;
                if (pid) {
                    if (!childrenMap[pid]) childrenMap[pid] = [];
                    childrenMap[pid].push(n);
                }
            });

            // Recursively expand all descendants
            function expandDescendants(nodeId) {
                var children = childrenMap[nodeId];
                if (children) {
                    children.forEach(function(child) {
                        child.data._expanded = true;
                        expandDescendants(child.data.id);
                    });
                }
            }

            // Find and expand the target node itself
            var target = state.allNodes.filter(function(n) { return String(n.data.id) === id; })[0];
            if (target) {
                target.data._expanded = true;
                expandDescendants(id);
            }

            // Re-render, fit to show all expanded nodes, then re-add icons
            chart.render();
            chart.fit();
            this._addNodeActionIcons();        }
    },

    toggleNextLevel: function (nodeId) {
        if (this._chart) {
            var id = String(nodeId);
            var state = this._chart.getChartState();
            var target = state.allNodes.filter(function (n) { return String(n.data.id) === id; })[0];
            if (!target) return;

            if (!target.children && target._children) {
                // Node is collapsed — expand first level
                target.children = target._children;
                target._children = null;
                target.data._expanded = true;
                if (target.children) {
                    target.children.forEach(function (c) { c.data._expanded = true; });
                }
            } else if (target.children) {
                // Node is expanded — find the deepest expanded frontier and expand one more level
                var expandedOneMore = false;

                function findAndExpandFrontier(node) {
                    if (!node.children) return;
                    node.children.forEach(function (child) {
                        if (child._children && !child.children) {
                            // This is a frontier node (has hidden children) — expand it
                            child.children = child._children;
                            child._children = null;
                            child.data._expanded = true;
                            if (child.children) {
                                child.children.forEach(function (gc) { gc.data._expanded = true; });
                            }
                            expandedOneMore = true;
                        } else if (child.children) {
                            // Already expanded — recurse deeper
                            findAndExpandFrontier(child);
                        }
                    });
                }

                findAndExpandFrontier(target);

                if (!expandedOneMore) {
                    // Fully expanded — collapse back to just direct children
                    function collapseAllDescendants(node) {
                        if (node.children) {
                            node.children.forEach(function (child) {
                                collapseAllDescendants(child);
                                if (child.children) {
                                    child._children = child.children;
                                    child.children = null;
                                    child.data._expanded = false;
                                }
                            });
                        }
                    }
                    collapseAllDescendants(target);
                }
            }

            this._chart.render();
            this._addNodeActionIcons();
        }
    },

    collapseNode: function (nodeId) {
        if (this._chart) {
            var id = String(nodeId);
            this._chart.setExpanded(id, false).render();
            // Re-add action icons after render
            this._addNodeActionIcons();        }
    },

    focusNode: function (nodeId) {
        if (!this._chart || !this._originalData) return;
        var id = String(nodeId);

        // Build descendant set from original data
        var childrenMap = {};
        this._originalData.forEach(function (n) {
            var pid = n.parentId;
            if (pid) {
                if (!childrenMap[pid]) childrenMap[pid] = [];
                childrenMap[pid].push(n.id);
            }
        });

        var descendants = {};
        descendants[id] = true;
        function collectDescendants(parentId) {
            var kids = childrenMap[parentId];
            if (kids) {
                kids.forEach(function (kid) {
                    descendants[kid] = true;
                    collectDescendants(kid);
                });
            }
        }
        collectDescendants(id);

        // Filter to only the focused node and its descendants
        var filtered = JSON.parse(JSON.stringify(
            this._originalData.filter(function (n) { return descendants[n.id]; })
        ));

        // Re-parent the focused node to become root
        filtered.forEach(function (n) {
            if (n.id === id) {
                n.parentId = null;
            }
        });

        // Find the node name for the breadcrumb callback
        var focusedNode = filtered.find(function (n) { return n.id === id; });
        var nodeName = focusedNode ? focusedNode.name : '';

        this._chart.data(filtered).render().fit();

        // Re-add action icons after render (render replaces g elements)
        this._addNodeActionIcons();
        // Notify Blazor
        if (this._dotNetRef) {
            this._dotNetRef.invokeMethodAsync('OnNodeFocusedJs', id, nodeName);
        }
    },

    resetToFull: function () {
        if (!this._chart || !this._originalData) return;
        var fullData = JSON.parse(JSON.stringify(this._originalData));
        this._chart.data(fullData).initialExpandLevel(1).render().fit();
        // Re-add action icons after render
        this._addNodeActionIcons();    },

    destroy: function () {
        if (this._resizeObserver) {
            this._resizeObserver.disconnect();
            this._resizeObserver = null;
        }
        if (this._chart) {
            this._chart = null;
        }
        this._dotNetRef = null;
        this._selectedNodeId = null;
    }
};

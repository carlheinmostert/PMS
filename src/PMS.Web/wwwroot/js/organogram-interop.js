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

                    // Action buttons inside the card (no position:absolute — Safari breaks with it in foreignObject)
                    var actions = '<div style="display:flex;gap:3px;float:right;margin:-2px -4px 0 0">'
                        + '<div onclick="event.stopPropagation();window.pmsOrganogram.focusNode(\'' + n.id + '\')" '
                        + 'style="width:20px;height:20px;border-radius:3px;background:rgba(255,255,255,0.15);display:flex;align-items:center;justify-content:center;cursor:pointer;color:rgba(255,255,255,0.6);font-size:12px" '
                        + 'title="Drill down">&#8853;</div>'
                        + '<div onclick="event.stopPropagation();window.pmsOrganogram.expandNode(\'' + n.id + '\')" '
                        + 'style="width:20px;height:20px;border-radius:3px;background:rgba(255,255,255,0.15);display:flex;align-items:center;justify-content:center;cursor:pointer;color:rgba(255,255,255,0.6);font-size:14px" '
                        + 'title="Expand">+</div>'
                        + '</div>';

                    if (n.nodeType === 'department') {
                        return '<div data-node-id="' + n.id + '" class="org-node" style="background:#000;border:2px solid #7a7a7a;border-radius:10px;padding:12px 16px;width:100%;height:100%;color:white;font-family:system-ui;overflow:hidden;cursor:pointer">'
                            + actions
                            + '<div style="font-size:14px;font-weight:700;color:#f0f3f6">' + n.name + '</div>'
                            + '<div style="font-size:12px;color:#fff;margin-top:4px">Head: ' + (n.title || 'Unassigned') + '</div>'
                            + '<div style="display:flex;gap:16px;margin-top:8px">'
                            + '<div style="color:#3b82f6;font-size:11px"><span style="font-weight:700;font-size:14px">' + (n.employeeCount || 0) + '</span> people</div>'
                            + '<div style="color:#6b7280;font-size:11px"><span style="font-weight:700;font-size:14px">' + (n.childDepartmentCount || 0) + '</span> sub-depts</div>'
                            + '</div></div>';
                    }

                    return '<div data-node-id="' + n.id + '" class="org-node" style="background:#1c2333;border:2px solid #3b82f6;border-radius:8px;width:100%;height:100%;font-family:system-ui;overflow:hidden;cursor:pointer">'
                        + '<div style="background:#3b82f6;padding:6px 12px;display:flex;align-items:center;gap:8px">'
                        + '<div style="width:28px;height:28px;border-radius:50%;background:#6b7280;display:flex;align-items:center;justify-content:center;color:#fff;font-size:11px;font-weight:700;flex-shrink:0">' + initials + '</div>'
                        + '<div style="color:#fff;font-size:12px;font-weight:600;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">' + n.name + headBadge + '</div>'
                        + '<div style="display:flex;gap:3px;flex-shrink:0">'
                        + '<div onclick="event.stopPropagation();window.pmsOrganogram.focusNode(\'' + n.id + '\')" style="width:18px;height:18px;border-radius:3px;background:rgba(255,255,255,0.2);display:flex;align-items:center;justify-content:center;cursor:pointer;color:rgba(255,255,255,0.7);font-size:11px" title="Drill down">&#8853;</div>'
                        + '<div onclick="event.stopPropagation();window.pmsOrganogram.expandNode(\'' + n.id + '\')" style="width:18px;height:18px;border-radius:3px;background:rgba(255,255,255,0.2);display:flex;align-items:center;justify-content:center;cursor:pointer;color:rgba(255,255,255,0.7);font-size:13px" title="Expand">+</div>'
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
            // Only re-render to adjust SVG size — don't re-fit (preserves user zoom/pan)
            // DO NOT call render() on resize — it breaks Safari's foreignObject positioning
            // The chart SVG auto-adjusts to container size without re-rendering
            var self = this;
            this._resizeObserver = new ResizeObserver(function () {
                // Intentionally empty — no render() call
            });
            this._resizeObserver.observe(container);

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
                var rect = document.createElementNS('http://www.w3.org/2000/svg', 'rect');
                rect.setAttribute('class', 'org-highlight-overlay');
                rect.setAttribute('x', '0');
                rect.setAttribute('y', '0');
                rect.setAttribute('width', w);
                rect.setAttribute('height', h);
                rect.setAttribute('rx', '8');
                rect.setAttribute('fill', 'none');
                rect.setAttribute('stroke', '#f59e0b');
                rect.setAttribute('stroke-width', '3');
                rect.setAttribute('pointer-events', 'none');
                g.appendChild(rect);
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

        // Action icons inside the card, top-right corner
        var iconBar = '<div style="position:absolute;top:4px;right:4px;display:flex;gap:3px;z-index:10">'
            + '<div onclick="event.stopPropagation();window.pmsOrganogram.focusNode(\'' + data.id + '\')" '
            + 'style="width:20px;height:20px;border-radius:3px;background:rgba(255,255,255,0.15);display:flex;align-items:center;justify-content:center;cursor:pointer;color:rgba(255,255,255,0.6);transition:all 0.15s" '
            + 'onmouseenter="this.style.background=\'rgba(59,130,246,0.5)\';this.style.color=\'#fff\'" '
            + 'onmouseleave="this.style.background=\'rgba(255,255,255,0.15)\';this.style.color=\'rgba(255,255,255,0.6)\'" '
            + 'title="Drill down">'
            + '<svg width="11" height="11" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><circle cx="11" cy="11" r="7"/><path d="M21 21l-4-4"/><path d="M11 8v6M8 11h6"/></svg>'
            + '</div>'
            + '<div onclick="event.stopPropagation();window.pmsOrganogram.expandNode(\'' + data.id + '\')" '
            + 'style="width:20px;height:20px;border-radius:3px;background:rgba(255,255,255,0.15);display:flex;align-items:center;justify-content:center;cursor:pointer;color:rgba(255,255,255,0.6);transition:all 0.15s" '
            + 'onmouseenter="this.style.background=\'rgba(16,185,129,0.5)\';this.style.color=\'#fff\'" '
            + 'onmouseleave="this.style.background=\'rgba(255,255,255,0.15)\';this.style.color=\'rgba(255,255,255,0.6)\'" '
            + 'title="Expand hierarchy">'
            + '<svg width="11" height="11" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><path d="M12 5v14"/><path d="M5 12h14"/></svg>'
            + '</div>'
            + '</div>';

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
                + iconBar
                + '<div style="color:#f0f3f6;font-size:14px;font-weight:700;padding-right:20px;display:flex;align-items:center">' + deptIcon + data.name + '</div>'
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
            + iconBar
            + '<div style="background:#3b82f6;padding:6px 12px;display:flex;align-items:center;gap:8px">'
            + '<div style="width:28px;height:28px;border-radius:50%;background:#6b7280;display:flex;align-items:center;justify-content:center;color:#fff;font-size:11px;font-weight:700;flex-shrink:0">' + initials + '</div>'
            + '<div style="color:#fff;font-size:12px;font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;display:flex;align-items:center;gap:6px">'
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
            // Ensure string IDs for d3-org-chart
            data.forEach(function (n) {
                if (n.id != null) n.id = String(n.id);
                if (n.parentId != null) n.parentId = String(n.parentId);
            });
            this._chart.data(data).render();
        }
    },

    setCentered: function (nodeId) {
        if (this._chart) {
            var id = String(nodeId);
            // Try to center without full re-render (which breaks Safari)
            var state = this._chart.getChartState();
            if (state && state.allNodes) {
                var node = state.allNodes.filter(function(n) { return String(n.data.id) === id; })[0];
                if (node && state.svg) {
                    // Use d3 zoom to pan to the node position
                    var x = node.x || 0;
                    var y = node.y || 0;
                    var svgWidth = state.svg.node().getBoundingClientRect().width;
                    var svgHeight = state.svg.node().getBoundingClientRect().height;
                    var transform = d3.zoomIdentity.translate(svgWidth / 2 - x, svgHeight / 2 - y);
                    state.svg.transition().duration(300).call(state.zoom.transform, transform);
                    return;
                }
            }
            // Fallback
            this._chart.setCentered(id).render();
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

            // Re-render and center
            chart.render();
            chart.setCentered(id).render();
        }
    },

    collapseNode: function (nodeId) {
        if (this._chart) {
            var id = String(nodeId);
            this._chart.setExpanded(id, false).render();
        }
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

        // Notify Blazor
        if (this._dotNetRef) {
            this._dotNetRef.invokeMethodAsync('OnNodeFocusedJs', id, nodeName);
        }
    },

    resetToFull: function () {
        if (!this._chart || !this._originalData) return;
        var fullData = JSON.parse(JSON.stringify(this._originalData));
        this._chart.data(fullData).initialExpandLevel(1).render().fit();
    },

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

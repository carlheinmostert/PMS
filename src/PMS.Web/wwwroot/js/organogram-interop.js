window.pmsOrganogram = {
    _chart: null,
    _dotNetRef: null,
    _lastClickX: 0,
    _lastClickY: 0,
    _originalData: null,

    init: function (containerId, data, options, dotNetRef) {
        this._dotNetRef = dotNetRef;
        var container = document.getElementById(containerId);
        if (!container || !data || data.length === 0) return;

        // Track mouse position for context menu positioning
        container.addEventListener('click', function (e) {
            window.pmsOrganogram._lastClickX = e.clientX;
            window.pmsOrganogram._lastClickY = e.clientY;
        }, true); // capture phase so we get coords before onNodeClick fires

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

        this._chart = new d3.OrgChart()
            .container('#' + containerId)
            .data(data)
            .initialExpandLevel(1)
            .nodeWidth(function (d) { return d.data.nodeType === 'department' ? 240 : 200; })
            .nodeHeight(function (d) { return d.data.nodeType === 'department' ? 100 : 80; })
            .compactMarginBetween(function (d) { return 25; })
            .compactMarginPair(function (d) { return 50; })
            .neighbourMargin(function (a, b) { return 25; })
            .siblingsMargin(function (d) { return 25; })
            .childrenMargin(function (d) { return 60; })
            .nodeContent(function (d) { return window.pmsOrganogram._renderNode(d); })
            .onNodeClick(function (d) {
                if (window.pmsOrganogram._dotNetRef) {
                    window.pmsOrganogram._dotNetRef.invokeMethodAsync(
                        'OnNodeClickedJs',
                        d.data.id,
                        d.data.nodeType,
                        window.pmsOrganogram._lastClickX,
                        window.pmsOrganogram._lastClickY
                    );
                }
            })
            .render();

        if (options && options.enableDragDrop) {
            this._chart.dragEnabled(true)
                .onNodeDrop(function (sourceId, targetId) {
                    if (window.pmsOrganogram._dotNetRef) {
                        window.pmsOrganogram._dotNetRef.invokeMethodAsync('OnNodeDroppedJs', sourceId, targetId);
                    }
                });
        }
    },

    _renderNode: function (d) {
        var data = d.data;
        var focusIcon = '<div onclick="event.stopPropagation();window.pmsOrganogram.focusNode(\'' + data.id + '\')" '
            + 'style="position:absolute;top:4px;right:4px;width:20px;height:20px;border-radius:50%;background:rgba(255,255,255,0.1);display:flex;align-items:center;justify-content:center;cursor:pointer;font-size:12px;color:#8b949e;z-index:1;transition:background 0.15s" '
            + 'onmouseenter="this.style.background=\'rgba(59,130,246,0.4)\';this.style.color=\'#fff\'" '
            + 'onmouseleave="this.style.background=\'rgba(255,255,255,0.1)\';this.style.color=\'#8b949e\'" '
            + 'title="Focus on this node">\u2295</div>';

        if (data.nodeType === 'department') {
            return '<div style="position:relative;background:#1c2333;border:2px solid #3b82f6;border-radius:10px;padding:16px 20px;width:100%;height:100%;font-family:system-ui,sans-serif;cursor:pointer">'
                + focusIcon
                + '<div style="color:#f0f3f6;font-size:14px;font-weight:700;padding-right:20px">' + data.name + '</div>'
                + '<div style="color:#8b949e;font-size:12px;margin-top:4px">Head: ' + (data.title || 'Unassigned') + '</div>'
                + '<div style="display:flex;gap:16px;margin-top:10px">'
                + '<div style="color:#3b82f6;font-size:11px"><span style="font-weight:700;font-size:14px">' + (data.employeeCount || 0) + '</span> people</div>'
                + '<div style="color:#6b7280;font-size:11px"><span style="font-weight:700;font-size:14px">' + (data.childDepartmentCount || 0) + '</span> sub-depts</div>'
                + '</div></div>';
        }

        var initials = data.name.split(' ').map(function(n) { return n[0]; }).join('').substring(0, 2);
        var reportsText = data.directReportsCount > 0
            ? '<div style="color:#3b82f6;font-size:11px;margin-top:4px">' + data.directReportsCount + ' direct reports</div>'
            : '';
        var headBadge = data.isDepartmentHead
            ? '<span style="background:#f59e0b;color:#000;font-size:9px;padding:1px 5px;border-radius:3px;margin-left:6px">HEAD</span>'
            : '';

        return '<div style="position:relative;background:#1c2333;border:2px solid #3b82f6;border-radius:8px;width:100%;height:100%;font-family:system-ui,sans-serif;overflow:hidden;cursor:pointer">'
            + focusIcon
            + '<div style="background:#3b82f6;padding:6px 12px;display:flex;align-items:center;gap:8px">'
            + '<div style="width:28px;height:28px;border-radius:50%;background:rgba(255,255,255,0.3);display:flex;align-items:center;justify-content:center;color:#fff;font-size:11px;font-weight:700;flex-shrink:0">' + initials + '</div>'
            + '<div style="color:#fff;font-size:12px;font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">' + data.name + headBadge + '</div>'
            + '</div>'
            + '<div style="padding:6px 12px">'
            + '<div style="color:#8b949e;font-size:11px">' + (data.title || '') + '</div>'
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
        if (this._chart) {
            this._chart = null;
        }
        this._dotNetRef = null;
    }
};

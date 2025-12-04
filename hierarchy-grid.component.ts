import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AgGridModule } from 'ag-grid-angular';
import {
  ColDef,
  GridApi,
  GridReadyEvent,
  IServerSideDatasource,
  IServerSideGetRowsParams,
  ModuleRegistry,
  RowModelType,
} from 'ag-grid-community';
import { ServerSideRowModelModule } from 'ag-grid-enterprise';
import { HierarchyService, ServerSideRequest, FilterModel } from '../services/hierarchy.service';

// Register ag-grid enterprise modules
ModuleRegistry.registerModules([ServerSideRowModelModule]);

@Component({
  selector: 'app-hierarchy-grid',
  standalone: true,
  imports: [CommonModule, AgGridModule],
  template: `
    <div class="grid-container">
      <h2>Hierarchy Tree View</h2>
      
      <div class="toolbar">
        <button (click)="seedData()" class="btn">Seed Sample Data</button>
        <button (click)="refreshGrid()" class="btn">Refresh Grid</button>
      </div>

      <ag-grid-angular
        class="ag-theme-alpine"
        [columnDefs]="columnDefs"
        [defaultColDef]="defaultColDef"
        [autoGroupColumnDef]="autoGroupColumnDef"
        [rowModelType]="rowModelType"
        [treeData]="true"
        [isServerSideGroup]="isServerSideGroup"
        [getServerSideGroupKey]="getServerSideGroupKey"
        [cacheBlockSize]="100"
        [maxBlocksInCache]="10"
        (gridReady)="onGridReady($event)"
      />
    </div>
  `,
  styles: [`
    .grid-container {
      height: 100%;
      display: flex;
      flex-direction: column;
      padding: 20px;
    }
    
    h2 {
      margin-bottom: 16px;
      color: #333;
    }
    
    .toolbar {
      margin-bottom: 12px;
      display: flex;
      gap: 8px;
    }
    
    .btn {
      padding: 8px 16px;
      background: #2196F3;
      color: white;
      border: none;
      border-radius: 4px;
      cursor: pointer;
      font-size: 14px;
    }
    
    .btn:hover {
      background: #1976D2;
    }
    
    ag-grid-angular {
      flex: 1;
      width: 100%;
      min-height: 500px;
    }
  `]
})
export class HierarchyGridComponent implements OnInit {
  private gridApi!: GridApi;
  
  rowModelType: RowModelType = 'serverSide';

  columnDefs: ColDef[] = [
    { 
      field: 'title', 
      headerName: 'Title',
      filter: 'agTextColumnFilter',
      filterParams: {
        filterOptions: ['contains', 'equals', 'startsWith', 'endsWith'],
        defaultOption: 'contains',
      }
    },
    { field: 'level', headerName: 'Level', width: 100 },
    { field: 'id', headerName: 'ID', width: 150 },
  ];

  defaultColDef: ColDef = {
    flex: 1,
    minWidth: 100,
    sortable: true,
    resizable: true,
  };

  autoGroupColumnDef: ColDef = {
    headerName: 'Category',
    minWidth: 300,
    cellRendererParams: {
      suppressCount: false,
    },
    filter: 'agTextColumnFilter',
    filterParams: {
      filterOptions: ['contains', 'equals', 'startsWith', 'endsWith'],
      defaultOption: 'contains',
    }
  };

  // Determines if a row is a group (has children)
  isServerSideGroup = (dataItem: any): boolean => {
    return dataItem.hasChildren;
  };

  // Returns the key for the group
  getServerSideGroupKey = (dataItem: any): string => {
    return dataItem.id;
  };

  constructor(private hierarchyService: HierarchyService) {}

  ngOnInit(): void {}

  onGridReady(params: GridReadyEvent): void {
    this.gridApi = params.api;
    this.gridApi.setGridOption('serverSideDatasource', this.createDatasource());
  }

  private createDatasource(): IServerSideDatasource {
    return {
      getRows: (params: IServerSideGetRowsParams) => {
        const request = this.buildRequest(params);
        
        // Use filtered endpoint if filter is present
        const hasFilter = request.filterModel && request.filterModel.length > 0;
        const apiCall = hasFilter 
          ? this.hierarchyService.getFilteredRows(request)
          : this.hierarchyService.getRows(request);

        apiCall.subscribe({
          next: (response) => {
            params.success({
              rowData: response.rowData,
              rowCount: response.rowCount,
            });
          },
          error: (error) => {
            console.error('Error fetching rows:', error);
            params.fail();
          }
        });
      }
    };
  }

  private buildRequest(params: IServerSideGetRowsParams): ServerSideRequest {
    const request: ServerSideRequest = {
      startRow: params.request.startRow ?? 0,
      endRow: params.request.endRow ?? 100,
      groupKeys: params.request.groupKeys ?? [],
      filterModel: [],
      sortModel: []
    };

    // Convert ag-grid filter model to our format
    if (params.request.filterModel) {
      const filterModel = params.request.filterModel as Record<string, any>;
      
      for (const [field, filter] of Object.entries(filterModel)) {
        if (filter && filter.filter) {
          request.filterModel.push({
            field: field === 'ag-Grid-AutoColumn' ? 'title' : field,
            filterType: filter.filterType || 'text',
            type: filter.type || 'contains',
            filter: filter.filter
          });
        }
      }
    }

    // Convert sort model
    if (params.request.sortModel && params.request.sortModel.length > 0) {
      request.sortModel = params.request.sortModel.map(sort => ({
        colId: sort.colId === 'ag-Grid-AutoColumn' ? 'title' : sort.colId,
        sort: sort.sort
      }));
    }

    return request;
  }

  seedData(): void {
    this.hierarchyService.seedData().subscribe({
      next: () => {
        console.log('Data seeded successfully');
        this.refreshGrid();
      },
      error: (error) => console.error('Error seeding data:', error)
    });
  }

  refreshGrid(): void {
    this.gridApi?.refreshServerSide({ purge: true });
  }
}

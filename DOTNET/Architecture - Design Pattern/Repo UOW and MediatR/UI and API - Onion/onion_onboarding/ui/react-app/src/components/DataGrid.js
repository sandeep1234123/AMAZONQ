import React, { useState, useMemo } from 'react';
import { FaSearch, FaSort, FaSortUp, FaSortDown } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';

const DataGrid = ({ data, columns, onRowAction, searchPlaceholder = "Search..." }) => {
  const { theme } = useTheme();
  const [searchTerm, setSearchTerm] = useState('');
  const [sortConfig, setSortConfig] = useState({ key: null, direction: 'asc' });

  const handleSort = (key) => {
    let direction = 'asc';
    if (sortConfig.key === key && sortConfig.direction === 'asc') {
      direction = 'desc';
    }
    setSortConfig({ key, direction });
  };

  const filteredAndSortedData = useMemo(() => {
    let filtered = data.filter(item =>
      columns.some(column => {
        const value = column.accessor ? item[column.accessor] : '';
        return String(value).toLowerCase().includes(searchTerm.toLowerCase());
      })
    );

    if (sortConfig.key) {
      filtered.sort((a, b) => {
        const aValue = a[sortConfig.key];
        const bValue = b[sortConfig.key];
        
        if (aValue < bValue) return sortConfig.direction === 'asc' ? -1 : 1;
        if (aValue > bValue) return sortConfig.direction === 'asc' ? 1 : -1;
        return 0;
      });
    }

    return filtered;
  }, [data, searchTerm, sortConfig, columns]);

  const getSortIcon = (columnKey) => {
    if (sortConfig.key !== columnKey) return <FaSort style={{ opacity: 0.3 }} />;
    return sortConfig.direction === 'asc' ? <FaSortUp /> : <FaSortDown />;
  };

  return (
    <div style={{ 
      background: `linear-gradient(135deg, ${theme.cardBg}f8, ${theme.surface}f8)`, 
      borderRadius: '20px', 
      padding: '20px', 
      boxShadow: `0 8px 32px ${theme.primary}15, 0 0 0 1px ${theme.border}40`,
      backdropFilter: 'blur(20px)',
      border: `1px solid ${theme.border}30`
    }}>
      {/* Search Bar */}
      <div style={{ marginBottom: '20px', position: 'relative', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <div style={{ position: 'relative', flex: 1, maxWidth: '400px' }}>
          <FaSearch style={{ 
            position: 'absolute', 
            left: '16px', 
            top: '50%', 
            transform: 'translateY(-50%)', 
            color: theme.primary,
            fontSize: '14px',
            opacity: 0.7
          }} />
          <input
            type="text"
            placeholder={searchPlaceholder}
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            style={{
              width: '100%',
              padding: '12px 16px 12px 44px',
              border: `2px solid ${theme.border}60`,
              borderRadius: '25px',
              fontSize: '14px',
              background: `${theme.surface}80`,
              backdropFilter: 'blur(10px)',
              color: theme.text,
              boxSizing: 'border-box',
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              fontFamily: theme.fontFamily,
              outline: 'none'
            }}
            onFocus={(e) => {
              e.target.style.borderColor = theme.primary;
              e.target.style.boxShadow = `0 0 0 3px ${theme.primary}20`;
            }}
            onBlur={(e) => {
              e.target.style.borderColor = `${theme.border}60`;
              e.target.style.boxShadow = 'none';
            }}
          />
        </div>
        <div style={{
          background: `linear-gradient(135deg, ${theme.primary}20, ${theme.secondary}20)`,
          padding: '8px 16px',
          borderRadius: '20px',
          fontSize: '12px',
          fontWeight: '600',
          color: theme.primary,
          border: `1px solid ${theme.primary}30`
        }}>
          {filteredAndSortedData.length} records
        </div>
      </div>

      {/* Data Table */}
      <div style={{ 
        overflowX: 'auto', 
        borderRadius: '16px', 
        border: `1px solid ${theme.border}40`,
        background: `${theme.surface}60`,
        backdropFilter: 'blur(10px)'
      }}>
        <table style={{ width: '100%', minWidth: '600px', borderCollapse: 'separate', borderSpacing: 0 }}>
          <thead>
            <tr style={{ 
              background: `linear-gradient(135deg, ${theme.primary}15, ${theme.secondary}15)`,
              borderBottom: `2px solid ${theme.primary}30`
            }}>
              {columns.map((column, index) => (
                <th
                  key={column.key}
                  onClick={() => column.sortable && handleSort(column.accessor)}
                  style={{
                    padding: '16px 20px',
                    textAlign: 'left',
                    fontWeight: '700',
                    color: theme.text,
                    fontSize: '13px',
                    cursor: column.sortable ? 'pointer' : 'default',
                    userSelect: 'none',
                    width: column.width || 'auto',
                    minWidth: column.width || 'auto',
                    maxWidth: column.width || 'auto',
                    fontFamily: theme.fontFamily,
                    textTransform: 'uppercase',
                    letterSpacing: '0.5px',
                    position: 'sticky',
                    top: 0,
                    zIndex: 10,
                    borderTopLeftRadius: index === 0 ? '16px' : '0',
                    borderTopRightRadius: index === columns.length - 1 ? '16px' : '0',
                    transition: 'all 0.2s ease'
                  }}
                  onMouseEnter={(e) => {
                    if (column.sortable) {
                      e.target.style.background = `linear-gradient(135deg, ${theme.primary}25, ${theme.secondary}25)`;
                    }
                  }}
                  onMouseLeave={(e) => {
                    e.target.style.background = `linear-gradient(135deg, ${theme.primary}15, ${theme.secondary}15)`;
                  }}
                >
                  <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
                    <span>{column.header}</span>
                    {column.sortable && (
                      <span style={{ 
                        fontSize: '12px', 
                        opacity: 0.7,
                        color: theme.primary,
                        transition: 'all 0.2s ease'
                      }}>
                        {getSortIcon(column.accessor)}
                      </span>
                    )}
                  </div>
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {filteredAndSortedData.length === 0 ? (
              <tr>
                <td colSpan={columns.length} style={{ 
                  padding: '60px', 
                  textAlign: 'center', 
                  color: theme.textMuted,
                  fontSize: '16px',
                  background: `linear-gradient(135deg, ${theme.surface}40, ${theme.cardBg}40)`
                }}>
                  <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: '12px' }}>
                    <div style={{
                      width: '48px',
                      height: '48px',
                      borderRadius: '50%',
                      background: `linear-gradient(135deg, ${theme.primary}20, ${theme.secondary}20)`,
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'center',
                      fontSize: '20px',
                      color: theme.primary
                    }}>
                      📊
                    </div>
                    <span style={{ fontWeight: '600' }}>No data found</span>
                  </div>
                </td>
              </tr>
            ) : (
              filteredAndSortedData.map((item, rowIndex) => (
  <tr
    key={item.id || rowIndex}
    style={{
      borderBottom: `1px solid ${theme.border}30`,
      backgroundColor:
        rowIndex % 2 === 0 ? `${theme.surface}40` : `${theme.cardBg}60`,
      transition: "all 0.3s cubic-bezier(0.4, 0, 0.2, 1)",
      cursor: "pointer",
    }}
  >
    {columns.map((column, colIndex) => {
      const cellValue = column.render
        ? column.render(item)                    // ✨ FIXED (no extra args)
        : column.accessor
        ? item[column.accessor]                  // ✨ FIXED (correct mapping)
        : "";

      return (
        <td
          key={`${rowIndex}-${column.key}`}
          style={{
            padding: "16px 20px",
            color: theme.text,
            fontSize: "13px",
            fontFamily: theme.fontFamily,
            verticalAlign: "middle",
            borderLeft:
              colIndex === 0
                ? "none"
                : `1px solid ${theme.border}20`,
            width: column.width || "auto",
          }}
        >
          {cellValue ?? ""}                       {/* ✨ Prevent shifting */}
        </td>
      );
    })}
  </tr>
))

            )}
          </tbody>
        </table>
      </div>



      <style>
        {`
          .data-row:hover {
            background: linear-gradient(135deg, ${theme.primary}08, ${theme.secondary}08) !important;
            transform: translateY(-2px) scale(1.001);
            box-shadow: 0 8px 25px ${theme.primary}20, 0 0 0 1px ${theme.primary}30 !important;
          }
          
          .data-row:hover::before {
            content: '';
            position: absolute;
            left: 0;
            top: 0;
            bottom: 0;
            width: 4px;
            background: linear-gradient(135deg, ${theme.primary}, ${theme.secondary});
            border-radius: 0 4px 4px 0;
          }
          
          .data-row {
            position: relative;
          }
          
          .data-row::before {
            content: '';
            position: absolute;
            left: 0;
            top: 0;
            bottom: 0;
            width: 0;
            background: linear-gradient(135deg, ${theme.primary}, ${theme.secondary});
            transition: width 0.3s ease;
            border-radius: 0 4px 4px 0;
          }
          
          @keyframes fadeInUp {
            from {
              opacity: 0;
              transform: translateY(20px);
            }
            to {
              opacity: 1;
              transform: translateY(0);
            }
          }
          
          .data-row {
            animation: fadeInUp 0.3s ease-out;
          }
          
          .data-row:nth-child(even) {
            animation-delay: 0.05s;
          }
          
          .data-row:nth-child(odd) {
            animation-delay: 0.1s;
          }
        `}
      </style>
    </div>
  );
};

export default DataGrid;
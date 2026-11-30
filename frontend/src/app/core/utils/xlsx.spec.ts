import { parseCsv, xlsxBlob, xlsxName } from './xlsx'

describe('xlsx', () => {
  it('reads the server CSV: semicolons, quotes and escaped quotes', () => {
    const rows = parseCsv(
      'number;buyer;total\nMD-1;"Rossi; Srl";1.234,50\nMD-2;"Bianchi ""Luca""";-12,00\n'
    )
    expect(rows).toEqual([
      ['number', 'buyer', 'total'],
      ['MD-1', 'Rossi; Srl', '1.234,50'],
      ['MD-2', 'Bianchi "Luca"', '-12,00'],
    ])
  })

  it('builds a zip workbook named .xlsx', async () => {
    const blob = xlsxBlob([['A', 'B'], ['x', 1]])
    const bytes = new Uint8Array(await blob.arrayBuffer())
    expect([bytes[0], bytes[1]]).toEqual([0x50, 0x4b]) // "PK"
    expect(blob.type).toContain('spreadsheetml')
    expect(xlsxName('services-2026-11.csv')).toBe('services-2026-11.xlsx')
  })
})

import axios from 'axios'
import { useAuthStore } from '../store/authStore'

const api = axios.create({ baseURL: '/api' })
api.interceptors.request.use(cfg => {
  const token = useAuthStore.getState().token
  if (token) cfg.headers.Authorization = `Bearer ${token}`
  return cfg
})
api.interceptors.response.use(r => r, err => {
  if (err.response?.status === 401) { useAuthStore.getState().logout(); window.location.href = '/login' }
  return Promise.reject(err)
})

// ─── Dummy data (replace with real API calls once backend/procedure is ready) ───

const DUMMY_ROWS = [
  { id:'mi_000001', meterNo:'12075783', installType:'LTCT', consumerName:'TESTSolarmeter1',    consumerNo:'',              dtCode:'1031362002', dtName:'DT-00001', zone:'Jaipur',  circle:'JCC-North', division:'XEN_CD-7_JCC', subDivision:'AEN_G-IV_JHOTWARA',  substation:'33/11KV KARDHANI SUBSTATION',   installedOn:'2026-07-17T12:11:32', lifecycleStage:'installed', overallSyncStatus:'pending', lastEvent:'Attribute Change' },
  { id:'mi_000002', meterNo:'11048822', installType:'DT',   consumerName:'Kardhani Talai Wala', consumerNo:'KNO10000002',   dtCode:'1031362002', dtName:'DT-00002', zone:'Jaipur',  circle:'JCC-North', division:'XEN_CD-7_JCC', subDivision:'AEN_G-IV_JHOTWARA',  substation:'33/11KV KARDHANI SUBSTATION',   installedOn:'2026-07-16T09:30:00', lifecycleStage:'installed', overallSyncStatus:'synced',  lastEvent:'Initial Sync' },
  { id:'mi_000003', meterNo:'12294119', installType:'WC',   consumerName:'Dummy Consumer',      consumerNo:'KNO10000003',   dtCode:'1015633004', dtName:'DT-00003', zone:'Jaipur',  circle:'JCC-North', division:'XEN_CD-8_JCC', subDivision:'AEN_G-V_MANSAROVAR',  substation:'33/11KV MANSAROVAR SUBSTATION', installedOn:'2026-06-20T14:00:00', lifecycleStage:'replaced',  overallSyncStatus:'failed',  lastEvent:'NSC' },
  { id:'mi_000004', meterNo:'10938217', installType:'HTCT', consumerName:'Genus Ind. Estate',   consumerNo:'KNO10000004',   dtCode:'1015633004', dtName:'DT-00004', zone:'Jodhpur', circle:'JDC-North', division:'XEN_CD-9_JDC', subDivision:'AEN_G-VI_VAISHALI',   substation:'33/11KV VAISHALI SUBSTATION',   installedOn:'2026-07-29T11:45:00', lifecycleStage:'installed', overallSyncStatus:'synced',  lastEvent:'MCO' },
  { id:'mi_000005', meterNo:'12075991', installType:'LTCT', consumerName:'Rathi Steels Pvt Ltd',consumerNo:'KNO10000005',   dtCode:'1031362002', dtName:'DT-00005', zone:'Jaipur',  circle:'JCC-South', division:'XEN_CD-7_JCC', subDivision:'AEN_G-VII_SANGANER', substation:'33/11KV SANGANER SUBSTATION',   installedOn:'2026-08-01T08:20:00', lifecycleStage:'inventory', overallSyncStatus:'synced',  lastEvent:'Internal Update' },
  { id:'mi_000006', meterNo:'10500123', installType:'DT',   consumerName:'Rajesh Kumar',        consumerNo:'KNO10000006',   dtCode:'1031362003', dtName:'DT-00006', zone:'Kota',    circle:'KTC-Central',division:'XEN_CD-10_KTC',subDivision:'AEN_G-VIII_TONK',    substation:'33/11KV TONK ROAD SUBSTATION',  installedOn:'2026-07-10T10:00:00', lifecycleStage:'installed', overallSyncStatus:'pending', lastEvent:'NSC' },
  { id:'mi_000007', meterNo:'10500124', installType:'WC',   consumerName:'Sunita Devi',         consumerNo:'KNO10000007',   dtCode:'1031362004', dtName:'DT-00007', zone:'Ajmer',   circle:'AJC-North', division:'XEN_CD-11_AJC',subDivision:'AEN_G-IV_JHOTWARA',  substation:'33/11KV SITAPURA SUBSTATION',   installedOn:'2026-07-05T16:30:00', lifecycleStage:'replaced',  overallSyncStatus:'failed',  lastEvent:'MCO' },
  { id:'mi_000008', meterNo:'10500125', installType:'HTCT', consumerName:'Mohan Lal',           consumerNo:'KNO10000008',   dtCode:'1031362005', dtName:'DT-00008', zone:'Bikaner', circle:'BKC-North', division:'XEN_CD-7_JCC', subDivision:'AEN_G-V_MANSAROVAR',  substation:'33/11KV MALVIYA NAGAR SUBSTATION',installedOn:'2026-06-28T13:15:00', lifecycleStage:'installed', overallSyncStatus:'synced',  lastEvent:'Attribute Change' },
  { id:'mi_000009', meterNo:'10500126', installType:'LTCT', consumerName:'Priya Sharma',        consumerNo:'',              dtCode:'1031362006', dtName:'DT-00009', zone:'Jaipur',  circle:'JCC-North', division:'XEN_CD-8_JCC', subDivision:'AEN_G-VI_VAISHALI',   substation:'33/11KV JAGATPURA SUBSTATION',  installedOn:'2026-08-02T09:00:00', lifecycleStage:'inventory', overallSyncStatus:'pending', lastEvent:'Initial Sync' },
  { id:'mi_000010', meterNo:'10500127', installType:'DT',   consumerName:'Vikram Singh',        consumerNo:'KNO10000010',   dtCode:'1031362007', dtName:'DT-00010', zone:'Jodhpur', circle:'JDC-South', division:'XEN_CD-9_JDC', subDivision:'AEN_G-VII_SANGANER', substation:'33/11KV SANGANER SUBSTATION',   installedOn:'2026-07-22T07:45:00', lifecycleStage:'installed', overallSyncStatus:'failed',  lastEvent:'NSC' },
]

// Sync matrix dummy per record
const DUMMY_MATRIX = {
  'mi_000001': [
    { targetSystem:'Asset',    operation:'InitialSync',     status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-07-17T12:16:00Z' },
    { targetSystem:'Asset',    operation:'NSC',             status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'Asset',    operation:'MCO',             status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'Asset',    operation:'AttributeChange', status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-08-03T18:42:00Z' },
    { targetSystem:'Asset',    operation:'InternalUpdate',  status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-08-03T18:42:00Z' },
    { targetSystem:'MI',       operation:'InitialSync',     status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-07-17T12:16:00Z' },
    { targetSystem:'MI',       operation:'NSC',             status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'MI',       operation:'MCO',             status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'MI',       operation:'AttributeChange', status:'pending',        failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-08-04T09:10:00Z' },
    { targetSystem:'MI',       operation:'InternalUpdate',  status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-08-03T18:42:00Z' },
    { targetSystem:'Consumer', operation:'InitialSync',     status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-07-17T12:16:00Z' },
    { targetSystem:'Consumer', operation:'NSC',             status:'failed',         failureReason:'CIS gateway timeout',   retryCount:3, retryLimit:3, lastAttempt:'2026-08-04T09:14:00Z' },
    { targetSystem:'Consumer', operation:'MCO',             status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'Consumer', operation:'AttributeChange', status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'Consumer', operation:'InternalUpdate',  status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-08-03T18:42:00Z' },
    { targetSystem:'SPM',      operation:'InitialSync',     status:'synced',         failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-07-17T12:16:00Z' },
    { targetSystem:'SPM',      operation:'NSC',             status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'SPM',      operation:'MCO',             status:'pending',        failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:'2026-08-04T09:10:00Z' },
    { targetSystem:'SPM',      operation:'AttributeChange', status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
    { targetSystem:'SPM',      operation:'InternalUpdate',  status:'not_applicable', failureReason:null,                    retryCount:0, retryLimit:3, lastAttempt:null },
  ]
}

const DUMMY_DETAIL = {
  'mi_000001': {
    id:'mi_000001', meterNo:'12075783', installType:'LTCT', consumerName:'TESTSolarmeter1',
    consumerNo:'', dtCode:'1031362002', dtName:'DT-00001',
    hierarchy:{ zone:'Jaipur', circle:'JCC-North', division:'XEN_CD-7_JCC', subDivision:'AEN_G-IV_JHOTWARA', substation:'33/11KV KARDHANI SUBSTATION' },
    installedOn:'2026-07-17T12:11:32', lifecycleStage:'installed', overallSyncStatus:'pending',
    lastEvent:'Attribute Change', supersededById:null,
    meteringMode:'AMI · Cellular', meterMake:'Genus (101)', phaseType:'3 Phase',
    actualMf:'1.000', ctRatio:'1.000', ptRatio:'1.000', dtRating:'50.000', tenderNo:'96',
    premisesType:'School', connectionType:'Permanent', consumerStatus:'Active', sanctionedLoad:'0.000',
    updateInfo:{ createdBy:'field.agent@jvvnl', approvedBy:'R. Sharma', lastModifiedOn:'2026-08-03T18:42:07', sourceChannel:'Mobile App v4.2', createdOn:'2026-07-17T12:11:32' }
  }
}

const DUMMY_PAYLOAD = {
  'mi_000001': {
    request: {
      method:'POST', endpoint:'/api/v1/datasets/stream',
      body: JSON.stringify({
        data:{ type:'dataset_stream', attributes:{
          dataset_id:'019f884b-cbc0-7017-b0ac-47c233cc14d0',
          rows:[{
            'Installation Type':'LTCT Meter',
            'Installation Date & Time':'2026-07-17T12:11:32',
            'Circle Code':'2104000',
            'DT Code':'1031362002',
            'Consumer Name':'TESTSolarmeter1',
            'Scan New Meter Serial No':'12075783',
            'Source':''
          }]
        }}
      }, null, 2)
    },
    response: {
      httpStatus:200, latencyMs:214,
      body: JSON.stringify({
        data:{ type:'dataset_stream_result', id:'strm_8f21ac93', attributes:{
          dataset_id:'019f884b-cbc0-7017-b0ac-47c233cc14d0',
          accepted_rows:1, rejected_rows:0,
          received_at:'2026-08-04T09:12:41Z'
        }}
      }, null, 2)
    }
  }
}

// ─── API functions (comment out dummy return and uncomment api call when backend ready) ───

export const miApi = {
  // TODO: replace dummy with → api.get('/v1/mi/records', { params }).then(r => r.data.data.attributes)
  search: async (params) => {
    // return api.get('/v1/mi/records', { params }).then(r => r.data.data.attributes)
    await new Promise(r => setTimeout(r, 300))
    let rows = [...DUMMY_ROWS]
    if (params.lifecycle)    rows = rows.filter(r => r.lifecycleStage === params.lifecycle)
    if (params.syncStatus && params.syncStatus !== 'all') rows = rows.filter(r => r.overallSyncStatus === params.syncStatus)
    if (params.meterNo)      rows = rows.filter(r => r.meterNo.includes(params.meterNo))
    if (params.consumerNo)   rows = rows.filter(r => r.consumerNo.includes(params.consumerNo))
    if (params.search)       rows = rows.filter(r => r.consumerName.toLowerCase().includes(params.search.toLowerCase()) || r.dtCode.includes(params.search) || r.dtName.toLowerCase().includes(params.search.toLowerCase()))
    if (params.installTypes?.length) rows = rows.filter(r => params.installTypes.includes(r.installType))
    if (params.zone)         rows = rows.filter(r => r.zone === params.zone)
    if (params.circle)       rows = rows.filter(r => r.circle === params.circle)
    if (params.division)     rows = rows.filter(r => r.division === params.division)
    const page = params.page || 1, pageSize = params.pageSize || 25
    const total = rows.length
    rows = rows.slice((page-1)*pageSize, page*pageSize)
    return { rows, totalCount: total, page, pageSize }
  },

  // TODO: replace dummy with → api.get(`/v1/mi/records/${id}`).then(r => r.data.data.attributes)
  getDetail: async (id) => {
    // return api.get(`/v1/mi/records/${id}`).then(r => r.data.data.attributes)
    await new Promise(r => setTimeout(r, 200))
    return DUMMY_DETAIL[id] || { ...DUMMY_ROWS.find(r => r.id === id), updateInfo:{ createdBy:'field.agent@jvvnl', approvedBy:'R. Sharma', lastModifiedOn:'2026-08-03T18:42:07', sourceChannel:'Mobile App v4.2', createdOn:'2026-07-17T12:11:32' }, meteringMode:'AMI · Cellular', meterMake:'Genus (101)', phaseType:'3 Phase', actualMf:'1.000', ctRatio:'1.000', ptRatio:'1.000', dtRating:'50.000', tenderNo:'96', premisesType:'School', connectionType:'Permanent', consumerStatus:'Active', sanctionedLoad:'0.000' }
  },

  // TODO: replace dummy with → api.get(`/v1/mi/records/${id}/sync-status`).then(r => r.data.data.attributes)
  getSyncMatrix: async (id) => {
    // return api.get(`/v1/mi/records/${id}/sync-status`).then(r => r.data.data.attributes)
    await new Promise(r => setTimeout(r, 200))
    return { recordId: id, cells: DUMMY_MATRIX[id] || DUMMY_MATRIX['mi_000001'] }
  },

  // TODO: replace dummy with → api.get(`/v1/mi/records/${id}/payload`).then(r => r.data.data.attributes)
  getPayload: async (id) => {
    // return api.get(`/v1/mi/records/${id}/payload`).then(r => r.data.data.attributes)
    await new Promise(r => setTimeout(r, 200))
    return DUMMY_PAYLOAD[id] || DUMMY_PAYLOAD['mi_000001']
  },

  // TODO: replace dummy with → api.post(`/v1/mi/records/${id}/sync-status/retry`, { data:{ attributes:{ targetSystem, operation } } }).then(r => r.data.data.attributes)
  retry: async (id, targetSystem, operation) => {
    // return api.post(`/v1/mi/records/${id}/sync-status/retry`, { data:{ attributes:{ targetSystem, operation } } }).then(r => r.data.data.attributes)
    await new Promise(r => setTimeout(r, 500))
    return { retryLogId: 'rl_' + Date.now(), status: 'pending', message: 'Retry accepted. Cell moved to pending.' }
  },

  // TODO: replace dummy with → api.get('/v1/mi/dashboard').then(r => r.data.data)
  getDashboard: async () => {
    // return api.get('/v1/mi/dashboard').then(r => r.data.data)
    await new Promise(r => setTimeout(r, 200))
    return { totalInstallations:1303, inventoryCount:284, installedCount:962, replacedCount:57, syncedCount:820, pendingCount:310, failedCount:173 }
  },

  // TODO: replace dummy with → api.get('/v1/mi/hierarchy', { params:{ level, parentValue } }).then(r => r.data.data)
  getHierarchy: async (level, parentValue) => {
    // return api.get('/v1/mi/hierarchy', { params:{ level, parentValue } }).then(r => r.data.data)
    await new Promise(r => setTimeout(r, 100))
    const map = {
      zone:        [{ value:'Jaipur', label:'Jaipur' },{ value:'Jodhpur', label:'Jodhpur' },{ value:'Kota', label:'Kota' },{ value:'Ajmer', label:'Ajmer' },{ value:'Bikaner', label:'Bikaner' }],
      circle:      [{ value:'JCC-North', label:'JCC — North' },{ value:'JCC-South', label:'JCC — South' },{ value:'JDC-North', label:'JDC — North' },{ value:'JDC-South', label:'JDC — South' },{ value:'KTC-Central', label:'KTC — Central' },{ value:'AJC-North', label:'AJC — North' },{ value:'BKC-North', label:'BKC — North' }],
      division:    [{ value:'XEN_CD-7_JCC', label:'XEN_CD-7_JCC' },{ value:'XEN_CD-8_JCC', label:'XEN_CD-8_JCC' },{ value:'XEN_CD-9_JDC', label:'XEN_CD-9_JDC' },{ value:'XEN_CD-10_KTC', label:'XEN_CD-10_KTC' },{ value:'XEN_CD-11_AJC', label:'XEN_CD-11_AJC' }],
      subdivision: [{ value:'AEN_G-IV_JHOTWARA', label:'AEN_G-IV_JHOTWARA' },{ value:'AEN_G-V_MANSAROVAR', label:'AEN_G-V_MANSAROVAR' },{ value:'AEN_G-VI_VAISHALI', label:'AEN_G-VI_VAISHALI' },{ value:'AEN_G-VII_SANGANER', label:'AEN_G-VII_SANGANER' },{ value:'AEN_G-VIII_TONK', label:'AEN_G-VIII_TONK' }],
      substation:  [{ value:'33/11KV KARDHANI SUBSTATION', label:'33/11KV KARDHANI' },{ value:'33/11KV MANSAROVAR SUBSTATION', label:'33/11KV MANSAROVAR' },{ value:'33/11KV VAISHALI SUBSTATION', label:'33/11KV VAISHALI' },{ value:'33/11KV SANGANER SUBSTATION', label:'33/11KV SANGANER' },{ value:'33/11KV TONK ROAD SUBSTATION', label:'33/11KV TONK ROAD' }],
    }
    return map[level] || []
  }
}

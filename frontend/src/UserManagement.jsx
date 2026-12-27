import React,{useEffect,useState,useCallback} from 'react'
import {RefreshCw,Search,Mail,Lock,Unlock} from 'lucide-react'
import {api} from './api.js'
const timestamp=value=>value?new Date(value).toLocaleString('en-IN'):'—'
const initial={rows:[],total:0,verified:0,pending:0,blocked:0,count:0,page:1,pageSize:25}
export default function UserManagement({token,currentEmail}){
  const [data,setData]=useState(initial),[search,setSearch]=useState(''),[filter,setFilter]=useState('all'),[page,setPage]=useState(1),[audit,setAudit]=useState([]),[busy,setBusy]=useState(false),[error,setError]=useState(''),[notice,setNotice]=useState('')
  const load=useCallback(async(currentSearch=search,currentFilter=filter,currentPage=page)=>{
    setBusy(true);setError('')
    try{const query=new URLSearchParams({search:currentSearch,status:currentFilter,page:currentPage});const [users,logs]=await Promise.all([api('/api/admin/users/?'+query.toString(),{token}),api('/api/admin/users/audit',{token})]);setData(users);setAudit(logs);setPage(users.page)}
    catch(e){setError(e.message)}finally{setBusy(false)}
  },[token,search,filter,page])
  useEffect(()=>{load('', 'all', 1)},[token]) // Initial load; subsequent filters submit explicitly.
  async function act(row,action,body){
    if(!window.confirm(action==='resend'?'Send a verification email to '+row.email+'?':action==='role'?(body.admin?'Grant administrator access to ':'Revoke administrator access from ')+row.email+'?':(body.blocked?'Block ':'Unblock ')+row.email+'?'))return
    setBusy(true);setError('');setNotice('')
    try{const result=await api('/api/admin/users/'+encodeURIComponent(row.id)+'/'+action,{token,method:action==='resend'?'POST':'PUT',...(body?{body}:{})});setNotice(result?.message||'Account updated.');await load()}
    catch(e){setError(e.message)}finally{setBusy(false)}
  }
  return <>
    <div className="page-heading"><div><h1>User management</h1><p>Manage registered accounts and verification status.</p></div><button className="button secondary" disabled={busy} onClick={()=>load()}><RefreshCw size={17} className={busy?'spin':''}/>Refresh users</button></div>
    <div className="metric-grid">{[['Registered',data.total],['Verified',data.verified],['Unverified',data.pending],['Blocked',data.blocked]].map(([label,value])=><article key={label} className="panel metric"><span>{label}</span><strong>{value}</strong></article>)}</div>
    {error&&<div role="alert" className="notice error">{error}</div>}{notice&&<div role="status" className="notice">{notice}</div>}
    <section className="panel admin-table"><h2>Accounts</h2>
      <form className="user-filters" onSubmit={e=>{e.preventDefault();load(search,filter,1)}}><label className="field"><span>Email search</span><input type="search" maxLength={254} placeholder="Search email address" value={search} onChange={e=>setSearch(e.target.value)}/></label><label className="field"><span>Status</span><select value={filter} onChange={e=>setFilter(e.target.value)}><option value="all">All accounts</option><option value="verified">Verified</option><option value="pending">Unverified</option><option value="blocked">Blocked</option></select></label><button className="button primary" disabled={busy}><Search size={16}/>Search</button></form>
      <div className="table-scroll"><table><thead><tr><th>Email</th><th>Role</th><th>Status</th><th>Registered</th><th>Last login</th><th>Reports</th><th>Actions</th></tr></thead><tbody>{data.rows.map(row=><tr key={row.id}><td>{row.email}</td><td>{row.isAdmin?'Admin':'User'}</td><td><span className={'status '+(row.isBlocked?'warning':row.emailConfirmed?'positive':'neutral')}>{row.isBlocked?'Blocked':row.emailConfirmed?'Verified':'Unverified'}</span></td><td>{timestamp(row.registeredAt)}</td><td>{timestamp(row.lastLoginAt)}</td><td>{row.savedReportCount}</td><td><div className="button-row">{!row.emailConfirmed&&!row.isBlocked&&<button className="button secondary small" disabled={busy} onClick={()=>act(row,'resend')}><Mail size={14}/>Resend</button>}{!row.isAdmin&&<button className="button secondary small" disabled={busy} onClick={()=>act(row,'block',{blocked:!row.isBlocked})}>{row.isBlocked?<Unlock size={14}/>:<Lock size={14}/>} {row.isBlocked?'Unblock':'Block'}</button>}{data.canManageRoles&&row.email!==currentEmail&&row.emailConfirmed&&!row.isBlocked&&<button className="button secondary small" disabled={busy} onClick={()=>act(row,'role',{admin:!row.isAdmin})}>{row.isAdmin?'Revoke admin':'Grant admin'}</button>}</div></td></tr>)}</tbody></table>{!data.rows.length&&<p className="muted">{busy?'Loading accounts…':'No matching accounts.'}</p>}</div>
      <div className="button-row"><button className="button secondary small" disabled={busy||page<=1} onClick={()=>load(search,filter,page-1)}>Previous</button><span>Page {page} · {data.count} accounts</span><button className="button secondary small" disabled={busy||page*data.pageSize>=data.count} onClick={()=>load(search,filter,page+1)}>Next</button></div><p className="muted">Registration and login timestamps are collected from this version onward. Role changes are restricted to the configured owner account.</p>
    </section>
    <section className="panel admin-table"><h2>Recent account audit</h2><div className="table-scroll"><table><thead><tr><th>Time</th><th>Action</th><th>Administrator</th><th>Account</th></tr></thead><tbody>{audit.map(row=><tr key={row.id}><td>{timestamp(row.at)}</td><td>{row.action.replace(/([a-z])([A-Z])/g,'$1 $2')}</td><td>{row.actor||'—'}</td><td>{row.target||'—'}</td></tr>)}</tbody></table>{!audit.length&&<p className="muted">No account administration events yet.</p>}</div></section>
  </>
}
